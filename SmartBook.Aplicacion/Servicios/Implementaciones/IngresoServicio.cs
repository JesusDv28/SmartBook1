using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Dominio.Entidades;
using SmartBook.Dominio.Excepciones;
using SmartBook.Persistencia.Repositorios.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class IngresoServicio : IIngresoServicio
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<IngresoServicio> _logger;

        public IngresoServicio(
            IUnitOfWork unitOfWork,
            ILogger<IngresoServicio> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<IngresoDto> CreateAsync(CrearIngresoPeticion dto)
        {
            if (dto.ValorCompra <= 0)
            {
                throw new ExcepcionReglaNegocio("El valor de compra debe ser mayor que 0.");
            }

            if (dto.ValorVentaPublico <= 0)
            {
                throw new ExcepcionReglaNegocio("El valor de venta al público debe ser mayor que 0.");
            }

            if (dto.Unidades <= 0)
            {
                throw new ExcepcionReglaNegocio("Las unidades deben ser mayores que 0.");
            }

            var libro = await _unitOfWork.Libros.GetByIdAsync(dto.LibroId);
            if (libro == null)
            {
                throw new ExcepcionReglaNegocio("Libro no encontrado.");
            }

            var year = DateTime.UtcNow.Year;
            var lote = await _unitOfWork.Ingresos.GetNextLoteNumberAsync(year);

            var ingreso = new Ingreso
            {
                Fecha = dto.Fecha,
                LibroId = dto.LibroId,
                Lote = lote,
                Unidades = dto.Unidades,
                ValorCompra = dto.ValorCompra,
                ValorVentaPublico = dto.ValorVentaPublico,
                FechaCreacion = DateTime.UtcNow
            };

            await _unitOfWork.Ingresos.AddAsync(ingreso);

            var inventario = await _unitOfWork.Inventarios.GetByLibroAndLoteAsync(dto.LibroId, lote);
            if (inventario == null)
            {
                inventario = new Inventario
                {
                    LibroId = dto.LibroId,
                    Lote = lote,
                    UnidadesDisponibles = dto.Unidades,
                    UnidadesVendidas = 0,
                    FechaCreacion = DateTime.UtcNow
                };
                await _unitOfWork.Inventarios.AddAsync(inventario);
            }
            else
            {
                inventario.UnidadesDisponibles += dto.Unidades;
                inventario.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Inventarios.UpdateAsync(inventario);
            }

            libro.Stock += dto.Unidades;
            libro.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Libros.UpdateAsync(libro);

            await _unitOfWork.SaveChangesAsync();

            var stockReal = await _unitOfWork.Inventarios.GetStockTotalByLibroIdAsync(dto.LibroId);
            if (libro.Stock != stockReal)
            {
                _logger.LogWarning("Sincronizando stock después de ingreso. Libro {LibroId}, Stock calculado: {StockCalculado}, Stock real: {StockReal}",
                    dto.LibroId, libro.Stock, stockReal);
                libro.Stock = stockReal;
                libro.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Libros.UpdateAsync(libro);
                await _unitOfWork.SaveChangesAsync();
            }

            _logger.LogInformation("Ingreso creado: Lote {Lote}, Libro {LibroId}, Unidades {Unidades}", lote, dto.LibroId, dto.Unidades);

            var ingresoGuardado = await _unitOfWork.Ingresos.GetByIdAsync(ingreso.Id);
            if (ingresoGuardado == null)
            {
                throw new ExcepcionReglaNegocio("Error al recuperar el ingreso creado.");
            }

            if (ingresoGuardado.Libro == null)
            {
                libro = await _unitOfWork.Libros.GetByIdAsync(ingresoGuardado.LibroId);
            }

            return new IngresoDto(
                ingresoGuardado.Id,
                ingresoGuardado.Fecha,
                ingresoGuardado.LibroId,
                libro?.Nombre ?? "N/A",
                ingresoGuardado.Lote,
                ingresoGuardado.Unidades,
                ingresoGuardado.ValorCompra,
                ingresoGuardado.ValorVentaPublico
            );
        }

        public async Task<IngresoDto?> GetByIdAsync(int id)
        {
            var ingreso = await _unitOfWork.Ingresos.GetByIdAsync(id);
            if (ingreso == null) return null;

            if (ingreso.Libro == null)
            {
                var libro = await _unitOfWork.Libros.GetByIdAsync(ingreso.LibroId);
            }

            return new IngresoDto(
                ingreso.Id,
                ingreso.Fecha,
                ingreso.LibroId,
                ingreso.Libro?.Nombre ?? "N/A",
                ingreso.Lote,
                ingreso.Unidades,
                ingreso.ValorCompra,
                ingreso.ValorVentaPublico
            );
        }

        public async Task<IEnumerable<IngresoResumenDto>> SearchAsync(DateTime? desde, DateTime? hasta, string? lote, int? libroId)
        {
            var ingresos = await _unitOfWork.Ingresos.SearchAsync(desde, hasta, lote, libroId);

            return ingresos.Select(i => new IngresoResumenDto(
                i.Id,
                i.Fecha,
                i.Libro?.Nombre ?? "N/A",
                i.Lote,
                i.Unidades,
                i.ValorCompra,
                i.ValorVentaPublico
            ));
        }
    }
}
