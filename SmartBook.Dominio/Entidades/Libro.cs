using SmartBook.Dominio.Enumeraciones;

namespace SmartBook.Dominio.Entidades
{
    public class Libro : BaseEntity
    {
        public string Nombre { get; set; }
        public string Nivel { get; set; }
        public int Stock { get; set; }
        public TipoLibro Tipo { get; set; }
        public string Editorial { get; set; }
        public string Edicion { get; set; }
    }
}