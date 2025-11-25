using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface IIngresoServicio
    {
        Task<IngresoDto> CreateAsync(CrearIngresoPeticion dto);
        Task<IngresoDto?> GetByIdAsync(int id);
        Task<IEnumerable<IngresoResumenDto>> SearchAsync(DateTime? desde, DateTime? hasta, string? lote, int? libroId);
    }
}
