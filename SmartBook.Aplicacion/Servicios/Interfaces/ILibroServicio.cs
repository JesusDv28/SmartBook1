using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface ILibroServicio
    {
        Task<LibroDto> CreateAsync(CrearLibroPeticion dto);
        Task<LibroDto?> GetByIdAsync(int id);
        Task<IEnumerable<LibroResumenDto>> SearchAsync(string? nombre, string? nivel, int? tipo, string? editorial, string? edicion);
        Task<LibroDto> UpdateAsync(int id, ActualizarLibroPeticion dto);
        Task SincronizarStockAsync(int libroId);
    }
}
