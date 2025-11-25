using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Extensions;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Dominio.Entidades;
using SmartBook.Dominio.Enumeraciones;
using SmartBook.Dominio.Excepciones;
using SmartBook.Persistencia.Repositorios.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class LibroServicio : ILibroServicio
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<LibroServicio> _logger;

        public LibroServicio(
            IUnitOfWork unitOfWork,
            ILogger<LibroServicio> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<LibroDto> CreateAsync(CrearLibroPeticion dto)
        {
            var tipoLibro = (TipoLibro)dto.Tipo;

            var libroExistente = await _unitOfWork.Libros.GetByUniqueKeyAsync(
                dto.Nombre.Sanitize(),
                dto.Nivel.Sanitize(),
                tipoLibro,
                dto.Edicion.Sanitize()
            );

            if (libroExistente != null)
            {
                throw new ExcepcionReglaNegocio("Ya existe un libro con el mismo nombre, nivel, tipo y edición.");
            }

            if (dto.Stock < 0)
            {
                throw new ExcepcionReglaNegocio("El stock no puede ser negativo.");
            }

            var libro = new Libro
            {
                Nombre = dto.Nombre.Sanitize(),
                Nivel = dto.Nivel.Sanitize(),
                Editorial = dto.Editorial.Sanitize(),
                Edicion = dto.Edicion.Sanitize(),
                Tipo = tipoLibro,
                Stock = dto.Stock,
                FechaCreacion = DateTime.UtcNow
            };

            await _unitOfWork.Libros.AddAsync(libro);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Libro creado: {Nombre}", libro.Nombre);

            return new LibroDto(
                libro.Id,
                libro.Nombre,
                libro.Nivel,
                libro.Stock,
                libro.Tipo,
                libro.Editorial,
                libro.Edicion,
                libro.FechaCreacion,
                libro.FechaActualizacion
            );
        }

        public async Task<LibroDto?> GetByIdAsync(int id)
        {
            var libro = await _unitOfWork.Libros.GetByIdAsync(id);
            if (libro == null) return null;

            var stockReal = await _unitOfWork.Inventarios.GetStockTotalByLibroIdAsync(id);
            if (libro.Stock != stockReal)
            {
                _logger.LogWarning("Stock desincronizado para libro {LibroId} ({Nombre}). Stock en Libros: {StockLibro}, Stock real en Inventarios: {StockReal}. Sincronizando...",
                    id, libro.Nombre, libro.Stock, stockReal);
                libro.Stock = stockReal;
                libro.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Libros.UpdateAsync(libro);
                await _unitOfWork.SaveChangesAsync();
            }

            return new LibroDto(
                libro.Id,
                libro.Nombre,
                libro.Nivel,
                libro.Stock,
                libro.Tipo,
                libro.Editorial,
                libro.Edicion,
                libro.FechaCreacion,
                libro.FechaActualizacion
            );
        }

        public async Task<IEnumerable<LibroResumenDto>> SearchAsync(string? nombre, string? nivel, int? tipo, string? editorial, string? edicion)
        {
            TipoLibro? tipoLibro = tipo.HasValue ? (TipoLibro?)tipo.Value : null;
            var libros = await _unitOfWork.Libros.SearchAsync(nombre, nivel, tipoLibro, editorial, edicion);

            var librosList = libros.ToList();
            bool necesitaGuardar = false;

            foreach (var libro in librosList)
            {
                var stockReal = await _unitOfWork.Inventarios.GetStockTotalByLibroIdAsync(libro.Id);
                if (libro.Stock != stockReal)
                {
                    _logger.LogInformation("Sincronizando stock en búsqueda para libro {LibroId} ({Nombre}). Stock anterior: {StockAnterior}, Stock real: {StockReal}",
                        libro.Id, libro.Nombre, libro.Stock, stockReal);
                    libro.Stock = stockReal;
                    libro.FechaActualizacion = DateTime.UtcNow;
                    await _unitOfWork.Libros.UpdateAsync(libro);
                    necesitaGuardar = true;
                }
            }

            if (necesitaGuardar)
            {
                await _unitOfWork.SaveChangesAsync();
            }

            return librosList.Select(l => new LibroResumenDto(
                l.Id,
                l.Nombre,
                l.Nivel,
                l.Stock,
                l.Tipo,
                l.Editorial,
                l.Edicion
            ));
        }

        public async Task<LibroDto> UpdateAsync(int id, ActualizarLibroPeticion dto)
        {
            var libro = await _unitOfWork.Libros.GetByIdAsync(id);
            if (libro == null)
            {
                throw new ExcepcionReglaNegocio("Libro no encontrado.");
            }

            var tipoLibro = (TipoLibro)dto.Tipo;
            var libroExistente = await _unitOfWork.Libros.GetByUniqueKeyAsync(
                dto.Nombre.Sanitize(),
                dto.Nivel.Sanitize(),
                tipoLibro,
                dto.Edicion.Sanitize()
            );

            if (libroExistente != null && libroExistente.Id != id)
            {
                throw new ExcepcionReglaNegocio("Ya existe un libro con el mismo nombre, nivel, tipo y edición.");
            }

            libro.Nombre = dto.Nombre.Sanitize();
            libro.Nivel = dto.Nivel.Sanitize();
            libro.Tipo = tipoLibro;
            libro.Editorial = dto.Editorial.Sanitize();
            libro.Edicion = dto.Edicion.Sanitize();

            if (dto.Stock.HasValue)
            {
                if (dto.Stock.Value < 0)
                {
                    throw new ExcepcionReglaNegocio("El stock no puede ser negativo.");
                }
                libro.Stock = dto.Stock.Value;
            }

            libro.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Libros.UpdateAsync(libro);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Libro actualizado: {Id}", libro.Id);

            return new LibroDto(
                libro.Id,
                libro.Nombre,
                libro.Nivel,
                libro.Stock,
                libro.Tipo,
                libro.Editorial,
                libro.Edicion,
                libro.FechaCreacion,
                libro.FechaActualizacion
            );
        }

        public async Task SincronizarStockAsync(int libroId)
        {
            var libro = await _unitOfWork.Libros.GetByIdAsync(libroId);
            if (libro == null)
            {
                throw new ExcepcionReglaNegocio("Libro no encontrado.");
            }

            var stockReal = await _unitOfWork.Inventarios.GetStockTotalByLibroIdAsync(libroId);
            if (libro.Stock != stockReal)
            {
                _logger.LogInformation("Sincronizando stock para libro {LibroId} ({Nombre}). Stock anterior: {StockAnterior}, Stock real: {StockReal}",
                    libroId, libro.Nombre, libro.Stock, stockReal);
                libro.Stock = stockReal;
                libro.FechaActualizacion = DateTime.UtcNow;
                await _unitOfWork.Libros.UpdateAsync(libro);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}
