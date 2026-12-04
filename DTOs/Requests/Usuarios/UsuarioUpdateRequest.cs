using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace computerChip.DTOs.Requests.Usuarios
{
    public class UsuarioUpdateRequest
    {
        
        public string? NombreCompleto { get; set; }
        public string? Celular { get; set; }
        public string? Pais { get; set; }
        public string? Provincia { get; set; }
        public string? Ciudad { get; set; }
        public string? Calle { get; set; }
        public string? Numero { get; set; }
    }
}
