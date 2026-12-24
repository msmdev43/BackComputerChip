
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace computerChip.Models
{
    [Table("mercadoPagoPedido")]
    public class MercadoPagoPedido
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int PedidoId { get; set; }

        [Required]
        [MaxLength(100)]
        public string PreferenciaId { get; set; } = string.Empty;

        [MaxLength(32)]
        public string? PaymentId { get; set; }

        [Required]
        [MaxLength(48)]
        public string ExternalReference { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Estado { get; set; } = "CREATED";

        [MaxLength(100)]
        public string? EstadoDetalle { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Monto { get; set; }

        [Required]
        [MaxLength(3)]
        public string Moneda { get; set; } = "ARS";

        [MaxLength(2048)]
        public string? InitPoint { get; set; }

        [MaxLength(2048)]
        public string? SandboxInitPoint { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public DateTime? FechaActualizacion { get; set; }

        public DateTime? FechaAprobacion { get; set; }

        [ForeignKey(nameof(PedidoId))]
        public virtual Pedidos Pedido { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string ClaveIdempotencia { get; set; } = string.Empty;
    }
}