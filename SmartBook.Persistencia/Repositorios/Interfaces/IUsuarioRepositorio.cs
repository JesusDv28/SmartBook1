using SmartBook.Dominio.Entidades;

namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface IUsuarioRepositorio : IRepository<Usuario>
    {
        Task<Usuario?> GetByEmailAsync(string email);
        Task<Usuario?> GetByIdentificacionAsync(string identificacion);
        Task<Usuario?> GetByTokenConfirmacionAsync(string token);
        Task<Usuario?> GetByTokenResetPasswordAsync(string token);
        Task<IEnumerable<Usuario>> SearchAsync(string? nombres, int? rolId);
    }
}
