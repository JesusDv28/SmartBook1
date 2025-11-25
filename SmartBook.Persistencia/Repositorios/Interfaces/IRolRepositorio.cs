using SmartBook.Dominio.Entidades;

namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface IRolRepositorio : IRepository<Rol>
    {
        Task<Rol?> GetByNombreAsync(string nombre);
        new Task<IEnumerable<Rol>> GetAllAsync();
    }
}
