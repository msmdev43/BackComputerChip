using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace computerChip.Models.TablasIntermedias
{
  
    [Table("usuario_has_favoritos")]
    [PrimaryKey(nameof(UsuarioId), nameof(ProductoId))]
    public class UsuarioFavoritos
        {
            [Column("usuario_id")]
            public int UsuarioId { get; set; }
            [ForeignKey("UsuarioId")]
            public virtual Usuarios Usuario { get; set; }

            [Column("producto_id")]
            public int ProductoId { get; set; }
            [ForeignKey("ProductoId")]
            public virtual Productos Producto { get; set; }

            [Column("createdAt")]
            public DateTime CreatedAt { get; set; } = DateTime.Now;
        }
    }
