using SmartBook.Dominio.Entidades;

namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface IIngresoRepositorio : IRepository<Ingreso>
    {
        Task<IEnumerable<Ingreso>> SearchAsync(DateTime? desde, DateTime? hasta, string? lote, int? libroId);
        Task<string> GetNextLoteNumberAsync(int year);
    }
}
