using AutoMapper;
using computerChip.DTOs.Requests.Admin;
using computerChip.DTOs.Requests.Atributo;
using computerChip.DTOs.Requests.Carrito;
using computerChip.DTOs.Requests.Categoria;
using computerChip.DTOs.Requests.Especificacion;
using computerChip.DTOs.Requests.Marcas;
using computerChip.DTOs.Requests.MetodoPago;
using computerChip.DTOs.Requests.Oferta;
using computerChip.DTOs.Requests.Pedido;
using computerChip.DTOs.Requests.Pregunta;
using computerChip.DTOs.Requests.Productos;
using computerChip.DTOs.Requests.PushToken;
using computerChip.DTOs.Requests.Soporte;
using computerChip.DTOs.Requests.Usuario;
using computerChip.DTOs.Requests.ZonaEnvio;
using computerChip.DTOs.Responses.AdminDashboard;
using computerChip.DTOs.Responses.Atributo;
using computerChip.DTOs.Responses.Auth;
using computerChip.DTOs.Responses.Carrito;
using computerChip.DTOs.Responses.Categoria;
using computerChip.DTOs.Responses.Especificacion;
using computerChip.DTOs.Responses.Marcas;
using computerChip.DTOs.Responses.MetodoPago;
using computerChip.DTOs.Responses.Oferta;
using computerChip.DTOs.Responses.Pedido;
using computerChip.DTOs.Responses.Productos;
using computerChip.DTOs.Responses.PushToken;
using computerChip.DTOs.Responses.Soporte;
using computerChip.DTOs.Responses.Usuario;
using computerChip.DTOs.Responses.ZonaEnvio;
using computerChip.Models;
using computerChip.Models.Enum;
using computerChip.Models.TablasIntermedias;

namespace computerChip.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // ============================================
            // ADMIN DASHBOARD y SOPORTE
            // ============================================
            CreateMap<AdminLoginRequest, Admin>();
            CreateMap<Admin, computerChip.DTOs.Responses.AdminDashboard.AdminResponse>()
    .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.id))
    .ForMember(dest => dest.Usuario, opt => opt.MapFrom(src => src.usuario))
    .ForMember(dest => dest.Email, opt => opt.Ignore())
    .ForMember(dest => dest.LastLogin, opt => opt.Ignore())
    .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
    .ForMember(dest => dest.Token, opt => opt.Ignore())
    .ForMember(dest => dest.IsActive, opt => opt.Ignore());

            CreateMap<SoporteCreateRequest, Soporte>();

            CreateMap<Admin, DashboardStatsResponse>();

            CreateMap<Soporte, SoporteResponse>();

            // ============================================
            // USUARIOS y ZONA DE ENVIO
            // ============================================
            CreateMap<UsuarioRegisterRequest, Usuarios>();
            CreateMap<UsuarioUpdateRequest, Usuarios>();

            CreateMap<ZonaEnvioCreateRequest, ZonaEnvio>();
            CreateMap<ZonaEnvioUpdateRequest, ZonaEnvio>();
            CreateMap<ZonaEnvioCostoRequest, ZonaEnvio>();

            CreateMap<Usuarios, UsuarioResponse>();
            CreateMap<Usuarios, UsuarioDetailResponse>();
            CreateMap<Usuarios, UsuarioResumenResponse>();
            CreateMap<Usuarios, UsuarioAdminResponse>();
            CreateMap<Usuarios, UsuarioLoginResponse>();

            CreateMap<ZonaEnvio, ZonaEnvioResponse>();
            CreateMap<ZonaEnvio, ZonaEnvioCostoResponse>();

            // ============================================
            // PRODUCTOS y ATRIBUTOS
            // ============================================
            CreateMap<ProductoCreateRequest, Productos>();
            CreateMap<ProductoSearchRequest, Productos>();
            CreateMap<ProductoStockRequest, Productos>();
            CreateMap<ProductoUpdateRequest, Productos>();

            CreateMap<AtributoCreateRequest, Atributos>();
            CreateMap<AtributoUpdateRequest, Atributos>();

            CreateMap<Atributos, AtributoResponse>()
                .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
                .ForMember(d => d.Nombre, o => o.MapFrom(s => s.nombre));

            CreateMap<Atributos, AtributoDetailResponse>()
                .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
                .ForMember(d => d.Nombre, o => o.MapFrom(s => s.nombre))
                .ForMember(d => d.Productos,
                    o => o.MapFrom(s => s.ProductosAtributos.Select(pa => pa.Productos)));

            // ---------- MAPEO PRINCIPAL DE PRODUCTO ----------
            CreateMap<Productos, ProductoResponse>()
                // Categorías → List<ProductoCategoriaResponse>
                .ForMember(d => d.Categorias,
                    o => o.MapFrom(s => s.CategoriasProductos.Select(cp => cp.Categorias)))
                // Marcas → List<ProductoMarcaResponse>
                .ForMember(d => d.Marcas,
                    o => o.MapFrom(s => s.ProductosMarcas.Select(pm => pm.Marcas)))
                // Imágenes → List<string> (solo URLs, ordenadas)
                .ForMember(d => d.Imagenes,
                    o => o.MapFrom(s => s.ProductosImagenes
                        .OrderBy(pi => pi.orden)
                        .Select(pi => pi.Imagenes.url)))
                // Especificaciones → List<ProductoEspecificacionResponse>
                .ForMember(d => d.Especificaciones,
                    o => o.MapFrom(s => s.ProductosEspecificaciones.Select(pe => pe.Especificaciones)))
                // Atributos → List<ProductoAtributoResponse>
                .ForMember(d => d.Atributos,
                    o => o.MapFrom(s => s.ProductoAtributos))
                // EnvioGratis: bool
                .ForMember(d => d.EnvioGratis,
                    o => o.MapFrom(s => s.envioGratis))
                .ForMember(d => d.ConsumoWatts,
                    o => o.MapFrom(s => s.consumoWatts))
                .ForMember(d => d.PotenciaWatts,
                    o => o.MapFrom(s => s.potenciaWatts))
                .ForMember(d => d.SoloOnline,
                    o => o.MapFrom(s => s.soloOnline));

            CreateMap<ProductosAtributos, AsignacionAtributoResponse>()
                .ForMember(d => d.ProductoId, o => o.MapFrom(s => s.productoId))
                .ForMember(d => d.ProductoNombre, o => o.MapFrom(s => s.Productos.nombre))
                .ForMember(d => d.AtributoId, o => o.MapFrom(s => s.atributoId))
                .ForMember(d => d.AtributoNombre, o => o.MapFrom(s => s.Atributos.nombre))
                .ForMember(d => d.Valor, o => o.MapFrom(s => s.valor));

            // ---------- MAPEOS DE TIPOS ANIDADOS ----------

            // Categoría → ProductoCategoriaResponse
            CreateMap<Categorias, ProductoCategoriaResponse>()
                .ForMember(d => d.nombre, o => o.MapFrom(s => s.nombre));

            // Marca → ProductoMarcaResponse
            CreateMap<Marcas, ProductoMarcaResponse>()
                .ForMember(d => d.nombre, o => o.MapFrom(s => s.nombre));

            // Imagen → ProductoImagenResponse (por si lo usás en otro DTO)
            CreateMap<ProductosImagenes, ProductoImagenResponse>()
                .ForMember(d => d.Id, o => o.MapFrom(s => s.Imagenes.id))
                .ForMember(d => d.Nombre, o => o.MapFrom(s => s.Imagenes.nombre))
                .ForMember(d => d.Url, o => o.MapFrom(s => s.Imagenes.url))
                .ForMember(d => d.Orden, o => o.MapFrom(s => s.orden));

            // Especificación → ProductoEspecificacionResponse
            CreateMap<Especificaciones, ProductoEspecificacionResponse>()
                .ForMember(d => d.Id, o => o.MapFrom(s => s.id))
                .ForMember(d => d.Titulo, o => o.MapFrom(s => s.titulo))
                .ForMember(d => d.Descripcion, o => o.MapFrom(s => s.descripcion));

            // Relación ProductosAtributos → ProductoAtributoResponse
            CreateMap<ProductosAtributos, ProductoAtributoResponse>()
                .ForMember(d => d.Id, o => o.MapFrom(s => s.atributoId))
                .ForMember(d => d.Nombre, o => o.MapFrom(s => s.Atributos.nombre))
                .ForMember(d => d.Valor, o => o.MapFrom(s => s.valor));

            // ---------- OTROS RESPONSES ----------
            CreateMap<Productos, ProductoListResponse>();

            CreateMap<Productos, ProductoMiniResponse>()
                .ForMember(d => d.ImagenPrincipal,
                    o => o.MapFrom(s => s.ProductosImagenes
                        .OrderBy(pi => pi.orden)
                        .Select(pi => pi.Imagenes.url)
                        .FirstOrDefault()));

            CreateMap<Productos, ProductoMasVendidoResponse>();

            // ============================================
            // CATEGORIAS
            // ============================================
            CreateMap<CategoriaCreateRequest, Categorias>();
            CreateMap<CategoriaUpdateRequest, Categorias>();

            CreateMap<Categorias, CategoriaResponse>();
            CreateMap<Categorias, CategoriaDetailResponse>();

            // ============================================
            // MARCAS
            // ============================================
            CreateMap<MarcaCreateRequest, Marcas>();
            CreateMap<MarcaUpdateRequest, Marcas>();

            CreateMap<Marcas, MarcaResponse>();
            CreateMap<Marcas, MarcaDetailResponse>();

            // ============================================
            // ESPECIFICACIONES
            // ============================================
            CreateMap<EspecificacionCreateRequest, Especificaciones>();
            CreateMap<EspecificacionUpdateRequest, Especificaciones>();

            CreateMap<Especificaciones, EspecificacionResponse>();

            // ============================================
            // PREGUNTAS
            // ============================================
            CreateMap<PreguntaCreateRequest, Preguntas>();
            CreateMap<PreguntaUpdateRequest, Preguntas>();
            CreateMap<PreguntaResponderRequest, Preguntas>();

            // ============================================
            // PEDIDOS, CARRITO y METODO PAGO
            // ============================================
            CreateMap<PedidoCreateRequest, Pedidos>();
            CreateMap<PedidoFilterRequest, Pedidos>();
            CreateMap<PedidoUpdateEstadoRequest, Pedidos>();

            CreateMap<CarritoAddItemRequest, Carrito>();
            CreateMap<CarritoUpdateItemRequest, Carrito>();
            CreateMap<CarritoRemoveItemRequest, Carrito>();

            CreateMap<MetodoPagoCreateRequest, MetodoPago>();
            CreateMap<MetodoPagoUpdateRequest, MetodoPago>();

            CreateMap<ItemPedido, PedidoItemResponse>()
                .ForMember(d => d.ProductoId,
                    o => o.MapFrom(s => s.ItemPedidoProductos
                        .Select(ip => ip.productoId).FirstOrDefault()))
                .ForMember(d => d.ProductoNombre,
                    o => o.MapFrom(s => s.nombreProducto))
                .ForMember(d => d.ProductoImagen,
                    o => o.MapFrom(s => s.ItemPedidoProductos
                        .SelectMany(ip => ip.Productos.ProductosImagenes
                            .OrderBy(pi => pi.orden)
                            .Select(pi => pi.Imagenes.url))
                        .FirstOrDefault()))
                .ForMember(d => d.Cantidad, o => o.MapFrom(s => s.cantidad))
                .ForMember(d => d.PrecioUnitario, o => o.MapFrom(s => s.precioUnitario))
                .ForMember(d => d.Subtotal, o => o.MapFrom(s => s.subtotal));

            CreateMap<Pedidos, PedidoResponse>()
                .ForMember(d => d.Numero, o => o.MapFrom(s => $"CC-{s.id:D6}"))
                .ForMember(d => d.Estado, o => o.MapFrom(s => s.estado.ToString()))
                .ForMember(d => d.EstadoPago, o => o.MapFrom(s => s.estadoPago))
                .ForMember(d => d.Subtotal, o => o.MapFrom(s => s.subtotal))
                .ForMember(d => d.Envio, o => o.MapFrom(s => s.envio))
                .ForMember(d => d.CompradorNombre, o => o.MapFrom(s => s.compradorNombre))
                .ForMember(d => d.CompradorEmail, o => o.MapFrom(s => s.compradorEmail))
                .ForMember(d => d.CompradorTelefono, o => o.MapFrom(s => s.compradorTelefono))
                .ForMember(d => d.EntregaTipo, o => o.MapFrom(s => s.entregaTipo))
                .ForMember(d => d.EntregaProvincia, o => o.MapFrom(s => s.entregaProvincia))
                .ForMember(d => d.EntregaCiudad, o => o.MapFrom(s => s.entregaCiudad))
                .ForMember(d => d.EntregaCodigoPostal, o => o.MapFrom(s => s.entregaCodigoPostal))
                .ForMember(d => d.DireccionEnvio, o => o.MapFrom(s => s.entregaDireccion))
                .ForMember(d => d.Observaciones, o => o.MapFrom(s => s.observaciones))
                .ForMember(d => d.MetodoPago, o => o.MapFrom(s => s.MetodoPago == null ? string.Empty : s.MetodoPago.tipo))
                .ForMember(d => d.ZonaEnvio, o => o.MapFrom(s => s.ZonaEnvio == null ? string.Empty : $"{s.ZonaEnvio.ciudad}, {s.ZonaEnvio.provincia}"))
                .ForMember(d => d.Items, o => o.MapFrom(s => s.Items))
                .ForMember(d => d.Usuario, o => o.MapFrom(s => s.Usuarios))
                .ForMember(d => d.Oferta, o => o.MapFrom(s => s.Ofertas));

            CreateMap<Pedidos, PedidoListResponse>()
                .ForMember(d => d.Numero, o => o.MapFrom(s => $"CC-{s.id:D6}"))
                .ForMember(d => d.Estado, o => o.MapFrom(s => s.estado.ToString()))
                .ForMember(d => d.EstadoPago, o => o.MapFrom(s => s.estadoPago))
                .ForMember(d => d.Subtotal, o => o.MapFrom(s => s.subtotal))
                .ForMember(d => d.Envio, o => o.MapFrom(s => s.envio))
                .ForMember(d => d.CompradorNombre, o => o.MapFrom(s => s.compradorNombre))
                .ForMember(d => d.CompradorEmail, o => o.MapFrom(s => s.compradorEmail))
                .ForMember(d => d.CompradorTelefono, o => o.MapFrom(s => s.compradorTelefono))
                .ForMember(d => d.EntregaTipo, o => o.MapFrom(s => s.entregaTipo))
                .ForMember(d => d.EntregaProvincia, o => o.MapFrom(s => s.entregaProvincia))
                .ForMember(d => d.EntregaCiudad, o => o.MapFrom(s => s.entregaCiudad))
                .ForMember(d => d.EntregaCodigoPostal, o => o.MapFrom(s => s.entregaCodigoPostal))
                .ForMember(d => d.DireccionEnvio, o => o.MapFrom(s => s.entregaDireccion))
                .ForMember(d => d.UsuarioNombre, o => o.MapFrom(s => s.compradorNombre))
                .ForMember(d => d.ItemsCount, o => o.MapFrom(s => s.Items.Count));

            CreateMap<Pedidos, PedidoStatsResponse>();

            CreateMap<Carrito, CarritoResponse>();

            CreateMap<MetodoPago, MetodoPagoResponse>();

            // ============================================
            // OFERTAS
            // ============================================
            CreateMap<OfertaCreateRequest, Ofertas>();
            CreateMap<OfertaUpdateRequest, Ofertas>();
            CreateMap<OfertaApplyRequest, Ofertas>();

            CreateMap<Ofertas, OfertaResponse>();
            CreateMap<Ofertas, OfertaListResponse>();
            CreateMap<Ofertas, OfertaProductoResponse>();
            CreateMap<Ofertas, OfertaResumenResponse>();

            // ============================================
            // PUSH TOKENS
            // ============================================
            CreateMap<PushTokenRegisterRequest, PushToken>();
            CreateMap<PushTokenSendRequest, PushToken>();

            CreateMap<PushToken, PushTokenResponse>();
            CreateMap<PushToken, PushTokenSendResponse>();
        }
    }
}