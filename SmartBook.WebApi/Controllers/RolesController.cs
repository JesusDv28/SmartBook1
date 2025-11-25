using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Persistencia.Repositorios.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartBook.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RolesController : ControllerBase
    {
        private readonly IRolRepositorio _rolRepositorio;
        private readonly ILogger<RolesController> _logger;

        public RolesController(IRolRepositorio rolRepositorio, ILogger<RolesController> logger)
        {
            _rolRepositorio = rolRepositorio;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RolDto>>> GetAll()
        {
            try
            {
                var roles = await _rolRepositorio.GetAllAsync();

                var dtos = roles.Select(r => new RolDto(
                    r.Id,
                    r.Nombre,
                    r.Descripcion,
                    r.FechaCreacion,
                    r.FechaActualizacion
                )).ToList();

                return Ok(dtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener roles");
                return StatusCode(500, new { message = "Ha ocurrido un error al procesar la solicitud." });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<RolDto>> GetById(int id)
        {
            try
            {
                var rol = await _rolRepositorio.GetByIdAsync(id);
                if (rol == null)
                {
                    return NotFound(new { message = $"Rol con ID {id} no encontrado." });
                }

                var dto = new RolDto(
                    rol.Id,
                    rol.Nombre,
                    rol.Descripcion,
                    rol.FechaCreacion,
                    rol.FechaActualizacion
                );

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener rol por ID: {Id}", id);
                return StatusCode(500, new { message = "Ha ocurrido un error al procesar la solicitud." });
            }
        }
    }
}

