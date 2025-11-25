using SmartBook.Dominio.Entidades;

namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface IVentaRepositorio : IRepository<Venta>
    {
        Task<Venta?> GetWithDetailsAsync(int id);
        Task<IEnumerable<Venta>> SearchAsync(DateTime? desde, DateTime? hasta, string? clienteIdentificacion, int? libroId);
    }
}
