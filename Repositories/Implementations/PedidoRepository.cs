using computerChip.Data;
using computerChip.Models;
using computerChip.Models.TablasIntermedias;
using computerChip.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using computerChip.Models.Enum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using computerChip.DTOs.Requests.Pedido;

namespace computerChip.Repositories.Implementations
{
    public class PedidoRepository : GenericRepository<Pedidos>, IPedidoRepository
    {
        private readonly ICarritoRepository _carritoRepository;

        public PedidoRepository(AppDbContext context, ICarritoRepository carritoRepository)
            : base(context)
        {
            _carritoRepository = carritoRepository;
        }

        public async Task<IEnumerable<Pedidos>> GetByUsuarioAsync(int usuarioId)
        {
            var pedidos = await IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.MetodoPago)
                .Include(p => p.ZonaEnvio)
                .Where(p => p.UsuarioId == usuarioId)
                .OrderByDescending(p => p.createdAt)
                .ToListAsync();

            return CombinarItems(pedidos);
        }

        public async Task<IEnumerable<Pedidos>> GetByEstadoAsync(EstadoPedido estado)
        {
            var pedidos = await IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.Usuarios)
                .Include(p => p.MetodoPago)
                .Where(p => p.estado == estado)
                .OrderByDescending(p => p.createdAt)
                .ToListAsync();

            return CombinarItems(pedidos);
        }

        public async Task<Pedidos?> GetWithFullDetailsAsync(int pedidoId)
        {
            var pedido = await IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.Usuarios)
                .Include(p => p.MetodoPago)
                .Include(p => p.ZonaEnvio)
                .Include(p => p.Ofertas)
                .FirstOrDefaultAsync(p => p.id == pedidoId);

            return pedido == null ? null : CombinarItems(pedido);
        }

        public async Task<IEnumerable<Pedidos>> GetPendingPedidosAsync()
        {
            return await GetByEstadoAsync(EstadoPedido.PENDIENTE);
        }

        public async Task<IEnumerable<Pedidos>> GetRecentPedidosAsync(int days)
        {
            var since = DateTime.Now.AddDays(-days);
            var pedidos = await IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.Usuarios)
                .Where(p => p.createdAt >= since)
                .OrderByDescending(p => p.createdAt)
                .ToListAsync();

            return CombinarItems(pedidos);
        }

        public async Task<decimal> GetTotalVentasAsync()
        {
            return await _context.Pedidos
                .Where(p => p.estado != EstadoPedido.CANCELADO && p.estadoPago == "APROBADO")
                .SumAsync(p => p.total);
        }

        public async Task<decimal> GetTotalVentasByPeriodoAsync(DateTime desde, DateTime hasta)
        {
            return await _context.Pedidos
                .Where(p =>
                    p.createdAt >= desde &&
                    p.createdAt <= hasta &&
                    p.estado != EstadoPedido.CANCELADO && p.estadoPago == "APROBADO")
                .SumAsync(p => p.total);
        }

        public async Task<int> GetPedidosCountByEstadoAsync(EstadoPedido estado)
        {
            return await _context.Pedidos
                .CountAsync(p => p.estado == estado);
        }

        public async Task<bool> UpdateEstadoAsync(int pedidoId, EstadoPedido nuevoEstado)
        {
            try
            {
                var pedido = await _context.Pedidos.FindAsync(pedidoId);
                if (pedido == null)
                    return false;

                if (pedido.estado == nuevoEstado)
                    return true;

                var transicionPermitida = pedido.estado switch
                {
                    EstadoPedido.PENDIENTE =>
                        nuevoEstado == EstadoPedido.CONFIRMADO || nuevoEstado == EstadoPedido.CANCELADO,
                    EstadoPedido.CONFIRMADO =>
                        nuevoEstado == EstadoPedido.ENVIADO || nuevoEstado == EstadoPedido.CANCELADO,
                    EstadoPedido.ENVIADO => nuevoEstado == EstadoPedido.ENTREGADO,
                    _ => false
                };

                if (!transicionPermitida)
                    return false;

                if (pedido.SolicitudCancelacion != null) return false;
                if ((nuevoEstado == EstadoPedido.ENVIADO || nuevoEstado == EstadoPedido.ENTREGADO)
                    && pedido.estadoPago != "APROBADO") return false;
                if (nuevoEstado == EstadoPedido.CANCELADO)
                {
                    if (pedido.estadoPago is not ("NO_SOLICITADO" or "POR_PAGAR" or "RECHAZADO")) return false;
                    pedido.estadoPago = "CANCELADO";
                }
                if (nuevoEstado == EstadoPedido.CONFIRMADO)
                {
                    if (pedido.total <= 0 || pedido.estadoPago is not
                        ("NO_SOLICITADO" or "POR_PAGAR" or "RECHAZADO" or "APROBADO")) return false;
                    if (pedido.estadoPago == "NO_SOLICITADO") pedido.estadoPago = "POR_PAGAR";
                }
                pedido.PagoRevision = Guid.NewGuid().ToString("N");
                pedido.estado = nuevoEstado;
                pedido.updatedAt = DateTime.Now;
                return await SaveChangesAsync();
            }
            catch
            {
                return false;
            }
        }

        public async Task<Pedidos?> CreatePedidoFromCarritoAsync(int carritoId)
        {
            try
            {
                var carrito = await _carritoRepository.GetCarritoWithProductsAsync(carritoId);
                if (carrito == null || !carrito.CarritoProductos.Any())
                    return null;

                var total = await _carritoRepository.GetCarritoTotalAsync(carritoId);

                var items = carrito.CarritoProductos.Select(cp => new ItemPedido
                {
                    cantidad = cp.cantidad,
                    subtotal = cp.cantidad * cp.precioUnitario,
                    ItemPedidoProductos = new List<ItemPedidoProductos>
                    {
                        new ItemPedidoProductos
                        {
                            productoId = cp.productoId
                        }
                    }
                }).ToList();

                var pedido = new Pedidos
                {
                    UsuarioId = carrito.usuarioId,
                    MetodoPagoId = 1,
                    ZonaEnvioId = 1,
                    estado = EstadoPedido.PENDIENTE,
                    total = total,
                    createdAt = DateTime.Now,
                    updatedAt = DateTime.Now,
                    Items = items
                };

                await AddAsync(pedido);
                await SaveChangesAsync();

                await _carritoRepository.ConvertCarritoToPedidoAsync(carritoId);

                return pedido;
            }
            catch
            {
                return null;
            }
        }

        public async Task<IEnumerable<Pedidos>> GetAllWithDetailsAsync()
        {
            var pedidos = await IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.Usuarios)
                .Include(p => p.MetodoPago)
                .Include(p => p.ZonaEnvio)
                .OrderByDescending(p => p.createdAt)
                .ToListAsync();

            return CombinarItems(pedidos);
        }

        public async Task<IEnumerable<Pedidos>> GetPedidosByDateRangeAsync(DateTime desde, DateTime hasta)
        {
            var pedidos = await IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.Usuarios)
                .Include(p => p.MetodoPago)
                .Where(p => p.createdAt >= desde && p.createdAt <= hasta)
                .OrderByDescending(p => p.createdAt)
                .ToListAsync();

            return CombinarItems(pedidos);
        }

        public async Task<decimal> GetPromedioVentaAsync()
        {
            return await _context.Pedidos
                .Where(p => p.estado != EstadoPedido.CANCELADO && p.estadoPago == "APROBADO")
                .AverageAsync(p => (decimal?)p.total) ?? 0m;
        }

        public async Task<decimal> GetMaxVentaAsync()
        {
            return await _context.Pedidos
                .Where(p => p.estado != EstadoPedido.CANCELADO && p.estadoPago == "APROBADO")
                .MaxAsync(p => (decimal?)p.total) ?? 0m;
        }

        public async Task<int> GetTotalPedidosAsync()
        {
            return await _context.Pedidos
                .CountAsync(p => p.estado != EstadoPedido.CANCELADO);
        }

        public async Task<bool> CancelPedidoAsync(int pedidoId)
        {
            return await UpdateEstadoAsync(pedidoId, EstadoPedido.CANCELADO);
        }

        public async Task<bool> ConfirmPedidoAsync(int pedidoId)
        {
            return await UpdateEstadoAsync(pedidoId, EstadoPedido.CONFIRMADO);
        }

        public async Task<IEnumerable<Pedidos>> GetFilteredAsync(PedidoFilterRequest filter)
        {
            IQueryable<Pedidos> query = IncluirItemsDeAmbasRelaciones(_context.Pedidos)
                .Include(p => p.Usuarios)
                .Include(p => p.MetodoPago)
                .Include(p => p.ZonaEnvio);


            if (!string.IsNullOrEmpty(filter.Estado) && Enum.TryParse<EstadoPedido>(filter.Estado, true, out var estado))
            {
                query = query.Where(p => p.estado == estado);
            }

            if (filter.UsuarioId.HasValue)
            {
                query = query.Where(p => p.UsuarioId == filter.UsuarioId.Value);
            }

            if (filter.FechaDesde.HasValue)
            {
                query = query.Where(p => p.createdAt >= filter.FechaDesde.Value);
            }

            if (filter.FechaHasta.HasValue)
            {
                query = query.Where(p => p.createdAt <= filter.FechaHasta.Value);
            }

            if (filter.TotalMin.HasValue)
            {
                query = query.Where(p => p.total >= filter.TotalMin.Value);
            }

            if (filter.TotalMax.HasValue)
            {
                query = query.Where(p => p.total <= filter.TotalMax.Value);
            }

            query = query
                .OrderByDescending(p => p.createdAt)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize);

            var pedidos = await query.ToListAsync();
            return CombinarItems(pedidos);
        }

        // El sistema tiene dos relaciones históricas para los ítems:
        // - Pedidos.Items mediante FK shadow Pedidosid (pedidos legacy).
        // - Pedidos.PedidosItemPedido mediante tabla intermedia (checkout nuevo).
        // Unificamos ambas lecturas en Items para que el DTO no dependa del origen.
        private static Pedidos CombinarItems(Pedidos pedido)
        {
            var itemsRelacionados = pedido.PedidosItemPedido?
                .Where(relacion => relacion.ItemPedido != null)
                .Select(relacion => relacion.ItemPedido)
                ?? Enumerable.Empty<ItemPedido>();

            pedido.Items = pedido.Items
                .Concat(itemsRelacionados)
                .GroupBy(item => item.id)
                .Select(grupo => grupo.First())
                .ToList();

            return pedido;
        }

        private static List<Pedidos> CombinarItems(List<Pedidos> pedidos)
        {
            foreach (var pedido in pedidos)
                CombinarItems(pedido);

            return pedidos;
        }

        private static IQueryable<Pedidos> IncluirItemsDeAmbasRelaciones(IQueryable<Pedidos> query)
        {
            return query
                .AsNoTracking()
                .Include(p => p.Items)
                    .ThenInclude(i => i.ItemPedidoProductos)
                        .ThenInclude(ip => ip.Productos)
                            .ThenInclude(pr => pr.ProductosImagenes)
                                .ThenInclude(pi => pi.Imagenes)
                .Include(p => p.PedidosItemPedido)
                    .ThenInclude(relacion => relacion.ItemPedido)
                        .ThenInclude(i => i.ItemPedidoProductos)
                            .ThenInclude(ip => ip.Productos)
                                .ThenInclude(pr => pr.ProductosImagenes)
                                    .ThenInclude(pi => pi.Imagenes)
                .AsSplitQuery();
        }
    }
}