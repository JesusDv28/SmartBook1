using SmartBook.Dominio.Entidades;
using SmartBook.Dominio.Enumeraciones;

namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface ILibroRepositorio : IRepository<Libro>
    {
        Task<Libro?> GetByUniqueKeyAsync(string nombre, string nivel, TipoLibro tipo, string edicion);
        Task<IEnumerable<Libro>> SearchAsync(string? nombre, string? nivel, TipoLibro? tipo, string? editorial, string? edicion);
    }
}
