using computerChip.Data;
using computerChip.DTOs.Responses;
using computerChip.Models;
using computerChip.Models.Enum;
using Microsoft.EntityFrameworkCore;

namespace computerChip.Services.Implementations
{
    public interface IMercadoPagoService
    {
        Task<MercadoPagoCheckoutResponse> CrearCheckoutAsync(Pedidos pedido);
    }
    public class MercadoPagoService : IMercadoPagoService
    {
        private readonly AppDbContext _context;
        private readonly MercadoPagoClient _mercadoPagoClient;

        public MercadoPagoService(
            AppDbContext context,
            MercadoPagoClient mercadoPagoClient)
        {
            _context = context;
            _mercadoPagoClient = mercadoPagoClient;
        }

        public async Task<MercadoPagoCheckoutResponse> CrearCheckoutAsync(
            Pedidos pedido)
        {
            ArgumentNullException.ThrowIfNull(pedido);

            if (!_mercadoPagoClient.Ready)
                throw new InvalidOperationException(
                    "Mercado Pago no está disponible.");

            if (pedido.id <= 0)
                throw new InvalidOperationException(
                    "El pedido no tiene un identificador válido.");

            if (pedido.estado is not (EstadoPedido.PENDIENTE or EstadoPedido.CONFIRMADO) ||
                pedido.SolicitudCancelacion != null)
            {
                throw new InvalidOperationException(
                    "El pedido no está habilitado para iniciar el pago.");
            }

            if (pedido.total <= 0)
                throw new InvalidOperationException(
                    "El importe del pedido no es válido.");

            if (pedido.estadoPago is not ("POR_PAGAR" or "NO_SOLICITADO" or "RECHAZADO"))
                throw new InvalidOperationException("Actualizá el estado del pedido antes de pagar.");

            // Buscar una preferencia anterior.
            var intentoExistente = await _context.MercadoPagoPedidos
                .AsNoTracking()
                .Where(x => x.PedidoId == pedido.id)
                .OrderByDescending(x => x.FechaCreacion)
                .FirstOrDefaultAsync();

            if (intentoExistente != null)
            {
                // Si el pago ya fue aprobado, no se debe iniciar otro checkout.
                if (pedido.PagoExpiraUtc == null || pedido.PagoExpiraUtc <= DateTime.UtcNow)
                    throw new CheckoutConflictException("El enlace de pago venció. Contactá a la tienda antes de repetir el pedido.");
                if (intentoExistente.Estado == "APPROVED")
                    throw new InvalidOperationException(
                        "El pedido ya tiene un pago aprobado.");

                var urlExistente = ObtenerUrl(intentoExistente);

                if (!string.IsNullOrWhiteSpace(urlExistente))
                {
                    await ActualizarPedidoConPreferenciaAsync(
                        pedido,
                        urlExistente);

                    return CrearRespuesta(intentoExistente, urlExistente);
                }
            }

            // El plazo comienza al abrir el pago después de la confirmación.
            if (string.IsNullOrWhiteSpace(pedido.PagoReferencia))
                pedido.PagoReferencia = $"CC-{Guid.NewGuid():N}";
            pedido.PagoExpiraUtc = DateTime.UtcNow.AddMinutes(30);

            // La misma clave se reutiliza en los reintentos de creación
            // de preferencia para este pedido.
            var idempotencyKey = $"cc-pref-{pedido.id}";

            var preference = await _mercadoPagoClient.Preference(
                pedido,
                idempotencyKey);

            var nuevoIntento = new MercadoPagoPedido
            {
                PedidoId = pedido.id,
                ClaveIdempotencia = idempotencyKey,
                PreferenciaId = preference.PreferenceId,
                ExternalReference = pedido.PagoReferencia,
                Estado = "CREATED",
                EstadoDetalle = "Preferencia de pago creada",
                Monto = pedido.total,
                Moneda = "ARS",
                InitPoint = preference.InitPoint,
                SandboxInitPoint = preference.SandboxInitPoint,
                FechaCreacion = DateTime.UtcNow,
                FechaActualizacion = DateTime.UtcNow
            };

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // Volver a consultar dentro de la operación de persistencia.
            // Esto ayuda a detectar si otra solicitud registró la preferencia.
            var intentoConcurrente = await _context.MercadoPagoPedidos
                .FirstOrDefaultAsync(x =>
                    x.PedidoId == pedido.id ||
                    x.PreferenciaId == preference.PreferenceId);

            if (intentoConcurrente != null)
            {
                await transaction.RollbackAsync();

                var urlConcurrente = ObtenerUrl(intentoConcurrente);

                if (string.IsNullOrWhiteSpace(urlConcurrente))
                    throw new InvalidOperationException(
                        "El intento de pago existente no tiene una URL disponible.");

                await ActualizarPedidoConPreferenciaAsync(
                    pedido,
                    urlConcurrente);

                return CrearRespuesta(intentoConcurrente, urlConcurrente);
            }

            _context.MercadoPagoPedidos.Add(nuevoIntento);

            pedido.PagoUrl = preference.CheckoutUrl;
            pedido.estadoPago = "POR_PAGAR";
            pedido.updatedAt = DateTime.Now;
            pedido.PagoRevision = Guid.NewGuid().ToString("N");

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return CrearRespuesta(
                nuevoIntento,
                preference.CheckoutUrl);
        }

        private string? ObtenerUrl(MercadoPagoPedido intento)
        {
            var live = _mercadoPagoClient.Ready &&
                       _mercadoPagoClient.IsLive;

            return live
                ? intento.InitPoint
                : intento.SandboxInitPoint;
        }

        private async Task ActualizarPedidoConPreferenciaAsync(
            Pedidos pedido,
            string url)
        {
            // No sobrescribir estados de pago que ya avanzaron.
            if (pedido.estadoPago is
                "EN_PROCESO" or
                "APROBADO" or
                "REEMBOLSADO" or
                "CONTRACARGO" or
                "EN_REVISION" or
                "REEMBOLSANDO")
            {
                throw new InvalidOperationException(
                    "El estado actual del pago no permite iniciar el checkout.");
            }

            pedido.PagoUrl = url;
            pedido.estadoPago = "POR_PAGAR";
            pedido.updatedAt = DateTime.Now;
            pedido.PagoRevision = Guid.NewGuid().ToString("N");

            await _context.SaveChangesAsync();
        }

        private static MercadoPagoCheckoutResponse CrearRespuesta(
            MercadoPagoPedido intento,
            string url)
        {
            return new MercadoPagoCheckoutResponse
            {
                PreferenciaId = intento.PreferenciaId,
                UrlPago = url,
                Estado = intento.Estado
            };
        }
    }
}
