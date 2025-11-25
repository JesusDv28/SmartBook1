namespace SmartBook.Dominio.Entidades
{
    public class DetalleVenta : BaseEntity
    {
        public int VentaId { get; set; }
        public Venta Venta { get; set; }

        public int LibroId { get; set; }
        public Libro Libro { get; set; }

        public string Lote { get; set; }
        public int Unidades { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}