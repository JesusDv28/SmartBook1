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
    [Authorize(Roles = "Administrador")]
    public class IngresosController : ControllerBase
    {
        private readonly IIngresoServicio _ingresoServicio;
        private readonly ILogger<IngresosController> _logger;

        public IngresosController(IIngresoServicio ingresoServicio, ILogger<IngresosController> logger)
        {
            _ingresoServicio = ingresoServicio;
            _logger = logger;
        }

        /// <summary>
        /// Crear un nuevo ingreso de libros
        /// </summary>
        /// <remarks>
        /// Solo los Administradores pueden crear ingresos de libros al inventario.
        /// </remarks>
        [HttpPost]
        public async Task<ActionResult<IngresoDto>> Create([FromBody] CrearIngresoPeticion dto)
        {
            try
            {
                var ingreso = await _ingresoServicio.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = ingreso.Id }, ingreso);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Obtener un ingreso por ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<IngresoDto>> GetById(int id)
        {
            var ingreso = await _ingresoServicio.GetByIdAsync(id);
            if (ingreso == null)
            {
                return NotFound();
            }
            return Ok(ingreso);
        }

        /// <summary>
        /// Buscar ingresos
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<IngresoResumenDto>>> Search(
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] string? lote,
            [FromQuery] int? libroId)
        {
            var ingresos = await _ingresoServicio.SearchAsync(desde, hasta, lote, libroId);
            return Ok(ingresos);
        }
    }
}
