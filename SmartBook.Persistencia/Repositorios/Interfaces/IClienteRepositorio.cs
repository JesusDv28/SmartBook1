using SmartBook.Dominio.Entidades;

namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface IClienteRepositorio : IRepository<Cliente>
    {
        Task<Cliente?> GetByIdentificacionAsync(string identificacion);
        Task<IEnumerable<Cliente>> SearchAsync(string? nombres);
    }
}
