namespace SmartBook.Dominio.Entidades
{
    public class Ingreso : BaseEntity
    {
        public DateTime Fecha { get; set; }
        public int LibroId { get; set; }
        public Libro Libro { get; set; }
        public string Lote { get; set; }
        public int Unidades { get; set; }
        public decimal ValorCompra { get; set; }
        public decimal ValorVentaPublico { get; set; }
    }
}