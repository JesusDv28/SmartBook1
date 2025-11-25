namespace SmartBook.Dominio.Entidades
{
    public class Inventario : BaseEntity
    {
        public int LibroId { get; set; }
        public Libro Libro { get; set; }
        public string Lote { get; set; }
        public int UnidadesDisponibles { get; set; }
        public int UnidadesVendidas { get; set; }
    }
}

