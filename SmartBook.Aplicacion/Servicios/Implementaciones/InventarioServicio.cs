using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class InventarioServicio : IInventarioServicio
    {
        private readonly IUnitOfWork _unitOfWork;

        public InventarioServicio(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<InventarioDto>> GetByLoteAsync(string lote)
        {
            var inventarios = await _unitOfWork.Inventarios.GetByLoteAsync(lote);

            return inventarios.Select(i => new InventarioDto(
                i.Id,
                i.LibroId,
                i.Libro?.Nombre ?? "N/A",
                i.Lote,
                i.UnidadesDisponibles,
                i.UnidadesVendidas
            ));
        }

        public async Task<IEnumerable<InventarioDto>> GetByLibroIdAsync(int libroId)
        {
            var inventarios = await _unitOfWork.Inventarios.GetByLibroIdAsync(libroId);

            return inventarios.Select(i => new InventarioDto(
                i.Id,
                i.LibroId,
                i.Libro?.Nombre ?? "N/A",
                i.Lote,
                i.UnidadesDisponibles,
                i.UnidadesVendidas
            ));
        }
    }
}

