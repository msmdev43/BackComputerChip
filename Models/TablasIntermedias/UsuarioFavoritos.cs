using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace computerChip.Models.TablasIntermedias
{
  
    [Table("usuario_has_favoritos")]
    [PrimaryKey(nameof(UsuarioId), nameof(ProductoId))]
    public class UsuarioFavoritos
        {
            [Column("usuario_id")]
            public int UsuarioId { get; set; }
            [ForeignKey("UsuarioId")]
            public virtual Usuarios? Usuario { get; set; }

            [Column("producto_id")]
            public int ProductoId { get; set; }
            [ForeignKey("ProductoId")]
            public virtual Productos? Producto { get; set; }

            [Column("createdAt")]
            public DateTime CreatedAt { get; set; } = DateTime.Now;
        }
    }
