using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface IVentaServicio
    {
        Task<VentaDto> CreateAsync(CrearVentaPeticion dto, int usuarioId, string baseUrl);
        Task<VentaDto?> GetByIdAsync(int id);
        Task<IEnumerable<VentaResumenDto>> SearchAsync(DateTime? desde, DateTime? hasta, string? clienteIdentificacion, int? libroId);
    }
}
