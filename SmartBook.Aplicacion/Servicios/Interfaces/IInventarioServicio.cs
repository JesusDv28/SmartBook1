using SmartBook.Aplicacion.Dtos.Respuestas;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface IInventarioServicio
    {
        Task<IEnumerable<InventarioDto>> GetByLoteAsync(string lote);
        Task<IEnumerable<InventarioDto>> GetByLibroIdAsync(int libroId);
    }
}

