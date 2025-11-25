using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Dominio.Excepciones;

namespace SmartBook.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrador,Vendedor")]
    public class ClientesController : ControllerBase
    {
        private readonly IClienteServicio _clienteServicio;
        private readonly ILogger<ClientesController> _logger;

        public ClientesController(IClienteServicio clienteServicio, ILogger<ClientesController> logger)
        {
            _clienteServicio = clienteServicio;
            _logger = logger;
        }

        /// <summary>
        /// Crear un nuevo cliente
        /// </summary>
        /// <remarks>
        /// Permite a Administradores y Vendedores crear clientes.
        /// 
        /// **Formato de fecha:** Debe ser ISO 8601 (YYYY-MM-DD o YYYY-MM-DDTHH:mm:ss)
        /// Ejemplo: "2006-02-10" o "2006-02-10T00:00:00"
        /// </remarks>
        /// <param name="dto">Datos del cliente a crear</param>
        /// <returns>Cliente creado</returns>
        [HttpPost]
        public async Task<ActionResult<ClienteDto>> Create([FromBody] CrearClientePeticion dto)
        {
            try
            {
                // Logging de información de autenticación para diagnóstico
                var userId = User.FindFirstValue("UserId");
                var userEmail = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
                var isAuthenticated = User.Identity?.IsAuthenticated ?? false;
                
                _logger.LogInformation("=== INTENTO DE CREAR CLIENTE ===");
                _logger.LogInformation("IsAuthenticated: {IsAuthenticated}", isAuthenticated);
                _logger.LogInformation("UserId: {UserId}", userId ?? "N/A");
                _logger.LogInformation("UserEmail: {Email}", userEmail ?? "N/A");
                _logger.LogInformation("Roles encontrados: {Roles}", string.Join(", ", roles));
                _logger.LogInformation("Roles requeridos: Administrador, Vendedor");
                _logger.LogInformation("Tiene rol Administrador: {HasAdmin}", roles.Contains("Administrador"));
                _logger.LogInformation("Tiene rol Vendedor: {HasVendedor}", roles.Contains("Vendedor"));
                _logger.LogInformation("Todos los claims: {Claims}", 
                    string.Join(", ", User.Claims.Select(c => $"{c.Type}={c.Value}")));

                // Validar que el DTO no sea null
                if (dto == null)
                {
                    _logger.LogWarning("Intento de crear cliente con DTO null");
                    return BadRequest(new { message = "El cuerpo de la solicitud no puede estar vacío." });
                }

                var cliente = await _clienteServicio.CreateAsync(dto);
                _logger.LogInformation("Cliente creado exitosamente: {Identificacion}", cliente.Identificacion);
                return CreatedAtAction(nameof(GetByIdentificacion), new { identificacion = cliente.Identificacion }, cliente);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                _logger.LogWarning(ex, "Error de regla de negocio al crear cliente: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear cliente. StackTrace: {StackTrace}", ex.StackTrace);
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["ASPNETCORE_ENVIRONMENT"] == "Development";
                return StatusCode(500, new { 
                    message = "Error interno del servidor al procesar la solicitud.", 
                    error = ex.Message,
                    innerException = ex.InnerException?.Message,
                    stackTrace = isDevelopment ? ex.StackTrace : null
                });
            }
        }

        /// <summary>
        /// Obtener un cliente por identificación
        /// </summary>
        [HttpGet("{identificacion}")]
        public async Task<ActionResult<ClienteDto>> GetByIdentificacion(string identificacion)
        {
            var cliente = await _clienteServicio.GetByIdentificacionAsync(identificacion);
            if (cliente == null)
            {
                return NotFound();
            }
            return Ok(cliente);
        }

        /// <summary>
        /// Buscar clientes
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ClienteResumenDto>>> Search([FromQuery] string? nombres)
        {
            var clientes = await _clienteServicio.SearchAsync(nombres);
            return Ok(clientes);
        }

        /// <summary>
        /// Actualizar un cliente
        /// </summary>
        [HttpPut("{identificacion}")]
        public async Task<ActionResult<ClienteDto>> Update(string identificacion, [FromBody] ActualizarClientePeticion dto)
        {
            try
            {
                var cliente = await _clienteServicio.UpdateAsync(identificacion, dto);
                return Ok(cliente);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
