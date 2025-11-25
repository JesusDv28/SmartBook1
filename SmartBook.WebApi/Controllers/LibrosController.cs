using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Dominio.Excepciones;

namespace SmartBook.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrador,Vendedor")]
    public class LibrosController : ControllerBase
    {
        private readonly ILibroServicio _libroServicio;
        private readonly ILogger<LibrosController> _logger;

        public LibrosController(ILibroServicio libroServicio, ILogger<LibrosController> logger)
        {
            _libroServicio = libroServicio;
            _logger = logger;
        }

        /// <summary>
        /// Crear un nuevo libro
        /// </summary>
        /// <remarks>
        /// Solo los Administradores pueden crear libros.
        /// </remarks>
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        public async Task<ActionResult<LibroDto>> Create([FromBody] CrearLibroPeticion dto)
        {
            try
            {
                var libro = await _libroServicio.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = libro.Id }, libro);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Obtener un libro por ID
        /// </summary>
        /// <remarks>
        /// Permite a Administradores y Vendedores consultar libros.
        /// </remarks>
        [HttpGet("{id}")]
        public async Task<ActionResult<LibroDto>> GetById(int id)
        {
            var libro = await _libroServicio.GetByIdAsync(id);
            if (libro == null)
            {
                return NotFound();
            }
            return Ok(libro);
        }

        /// <summary>
        /// Buscar libros
        /// </summary>
        /// <remarks>
        /// Permite a Administradores y Vendedores buscar libros.
        /// </remarks>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<LibroResumenDto>>> Search(
            [FromQuery] string? nombre,
            [FromQuery] string? nivel,
            [FromQuery] int? tipo,
            [FromQuery] string? editorial,
            [FromQuery] string? edicion)
        {
            var libros = await _libroServicio.SearchAsync(nombre, nivel, tipo, editorial, edicion);
            return Ok(libros);
        }

        /// <summary>
        /// Actualizar un libro
        /// </summary>
        /// <remarks>
        /// Solo los Administradores pueden actualizar libros.
        /// </remarks>
        [HttpPut("{id}")]
        [Authorize(Roles = "Administrador")]
        public async Task<ActionResult<LibroDto>> Update(int id, [FromBody] ActualizarLibroPeticion dto)
        {
            try
            {
                var libro = await _libroServicio.UpdateAsync(id, dto);
                return Ok(libro);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Sincronizar stock del libro con inventarios reales
        /// </summary>
        /// <param name="id">ID del libro</param>
        /// <returns>Mensaje de confirmación</returns>
        [HttpPost("{id}/sincronizar-stock")]
        [Authorize(Roles = "Administrador")]
        public async Task<ActionResult> SincronizarStock(int id)
        {
            try
            {
                await _libroServicio.SincronizarStockAsync(id);
                return Ok(new { message = "Stock sincronizado correctamente." });
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
