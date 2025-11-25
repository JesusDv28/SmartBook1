using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface IClienteServicio
    {
        Task<ClienteDto> CreateAsync(CrearClientePeticion dto);
        Task<ClienteDto?> GetByIdentificacionAsync(string identificacion);
        Task<IEnumerable<ClienteResumenDto>> SearchAsync(string? nombres);
        Task<ClienteDto> UpdateAsync(string identificacion, ActualizarClientePeticion dto);
    }
}
