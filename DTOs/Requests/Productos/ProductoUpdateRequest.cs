namespace computerChip.DTOs.Requests.Productos
{
    public class ProductoUpdateRequest
    {
        public string? Nombre { get; set; }
        public decimal? Precio { get; set; }
        public decimal? PrecioOferta { get; set; }
        public string? Garantia { get; set; }
        public bool? Stock { get; set; }  // ✅ true = disponible, false = no disponible
        public int? EnvioGratis { get; set; }
        [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
        public int? ConsumoWatts { get; set; }
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int? PotenciaWatts { get; set; }
        public bool SoloOnline { get; set; } = false;
        public string? CodigoSerie { get; set; }
    }
}
