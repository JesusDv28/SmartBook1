using System.Security.Claims;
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
    public class VentasController : ControllerBase
    {
        private readonly IVentaServicio _ventaServicio;
        private readonly ILogger<VentasController> _logger;

        public VentasController(IVentaServicio ventaServicio, ILogger<VentasController> logger)
        {
            _ventaServicio = ventaServicio;
            _logger = logger;
        }

        /// <summary>
        /// Crear una nueva venta
        /// </summary>
        /// <remarks>
        /// Permite a Administradores y Vendedores crear ventas.
        /// </remarks>
        [HttpPost]
        public async Task<ActionResult<VentaDto>> Create([FromBody] CrearVentaPeticion dto)
        {
            try
            {
                var userIdClaim = User.FindFirstValue("UserId");
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var usuarioId))
                {
                    return Unauthorized(new { message = "Usuario no válido." });
                }

                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var venta = await _ventaServicio.CreateAsync(dto, usuarioId, baseUrl);

                return CreatedAtAction(nameof(GetById), new { id = venta.Id }, venta);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Obtener una venta por ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<VentaDto>> GetById(int id)
        {
            var venta = await _ventaServicio.GetByIdAsync(id);
            if (venta == null)
            {
                return NotFound();
            }
            return Ok(venta);
        }

        /// <summary>
        /// Buscar ventas
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<VentaResumenDto>>> Search(
            [FromQuery] DateTime? desde,
            [FromQuery] DateTime? hasta,
            [FromQuery] string? clienteIdentificacion,
            [FromQuery] int? libroId)
        {
            var ventas = await _ventaServicio.SearchAsync(desde, hasta, clienteIdentificacion, libroId);
            return Ok(ventas);
        }
    }
}
