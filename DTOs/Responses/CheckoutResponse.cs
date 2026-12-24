
using System.Collections.Generic;

namespace computerChip.DTOs.Responses
{
    // ============================================
    // RESPUESTA DE COTIZACIÓN
    // ============================================
    public class CheckoutResponse
    {
        public string CotizacionId { get; set; } = string.Empty;

        public List<ItemCotizacionResponse> Items { get; set; } = new();

        public decimal Subtotal { get; set; }

        public decimal Envio { get; set; }

        public decimal Total { get; set; }

        public bool PuedeConfirmar { get; set; }

        public List<string> Advertencias { get; set; } = new();
    }

    public class CheckoutPedidoResponse
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public string EstadoPedido { get; set; } = string.Empty;
        public string EstadoPago { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;

        public string? UrlPago { get; set; }
        public string? PreferenciaId { get; set; }
    }

    public class MercadoPagoPreferenceResponse
    {
        public string PreferenceId { get; set; } = string.Empty;
        public string InitPoint { get; set; } = string.Empty;
        public string SandboxInitPoint { get; set; } = string.Empty;
        public string CheckoutUrl { get; set; } = string.Empty;
    }

    public class MercadoPagoCheckoutResponse
    {
        public string PreferenciaId { get; set; } = string.Empty;
        public string UrlPago { get; set; } = string.Empty;
        public string Estado { get; set; } = "PENDIENTE";
    }

    // ============================================
    // PRODUCTOS COTIZADOS
    // ============================================
    public class ItemCotizacionResponse
    {
        public int ProductoId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public int Cantidad { get; set; }

        public decimal Subtotal { get; set; }
    }
}

