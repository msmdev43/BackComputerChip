namespace computerChip.DTOs.Responses.Productos
{
    public class ProductoResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public decimal? PrecioOferta { get; set; }
        public string Garantia { get; set; } = string.Empty;
        public bool Stock { get; set; } 
        public string StockText => Stock ? "Disponible" : "No disponible";
        public bool EnvioGratis { get; set; }
        public int? ConsumoWatts { get; set; }
        public int? PotenciaWatts { get; set; }
        public bool SoloOnline { get; set; }
        public string? CodigoSerie { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ProductoCategoriaResponse> Categorias { get; set; } = new();
        public List<ProductoMarcaResponse> Marcas { get; set; } = new();
        public List<string> Imagenes { get; set; } = new();
        public List<ProductoEspecificacionResponse> Especificaciones { get; set; } = new();
        public List<ProductoAtributoResponse> Atributos { get; set; } = new();
        public bool IsOnSale => PrecioOferta.HasValue && PrecioOferta < Precio;
        public decimal? Descuento => IsOnSale ? Precio - PrecioOferta : null;
        public decimal? DescuentoPorcentaje => Precio > 0 && PrecioOferta is decimal oferta && oferta < Precio
            ? Math.Round(((Precio - oferta) / Precio) * 100, 0)
            : null;
    }

    public class ProductoEspecificacionResponse
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class ProductoAtributoResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
    }

    public class ProductoCategoriaResponse
    {
        public string nombre { get; set; } = string.Empty;
    }

    public class ProductoMarcaResponse
    {
        public string nombre { get; set; } = string.Empty;
    }

    public class ProductoMiniResponse
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public bool Stock { get; set; }
        public string? ImagenPrincipal { get; set; }
    }
}