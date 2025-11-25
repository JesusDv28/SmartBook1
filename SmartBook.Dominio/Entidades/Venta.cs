namespace SmartBook.Dominio.Entidades
{
    public class Venta : BaseEntity
    {
        public string NumeroReciboPago { get; set; }
        public DateTime Fecha { get; set; }
        public int ClienteId { get; set; }
        public Cliente Cliente { get; set; }
        public int UsuarioId { get; set; }
        public Usuario Usuario { get; set; }
        public string? Observaciones { get; set; }
        public decimal Total { get; set; }

        public ICollection<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
    }
}