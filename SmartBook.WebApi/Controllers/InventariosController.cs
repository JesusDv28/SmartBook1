using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Servicios.Interfaces;

namespace SmartBook.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrador,Vendedor")]
    public class InventariosController : ControllerBase
    {
        private readonly IInventarioServicio _inventarioServicio;
        private readonly ILogger<InventariosController> _logger;

        public InventariosController(IInventarioServicio inventarioServicio, ILogger<InventariosController> logger)
        {
            _inventarioServicio = inventarioServicio;
            _logger = logger;
        }

        /// <summary>
        /// Obtener inventarios por lote
        /// </summary>
        /// <param name="lote">Número de lote</param>
        /// <returns>Lista de inventarios del lote</returns>
        [HttpGet("lote/{lote}")]
        public async Task<ActionResult<IEnumerable<InventarioDto>>> GetByLote(string lote)
        {
            var inventarios = await _inventarioServicio.GetByLoteAsync(lote);
            return Ok(inventarios);
        }

        /// <summary>
        /// Obtener inventarios por ID de libro
        /// </summary>
        /// <param name="libroId">ID del libro</param>
        /// <returns>Lista de inventarios del libro</returns>
        [HttpGet("{libroId}")]
        public async Task<ActionResult<IEnumerable<InventarioDto>>> GetByLibroId(int libroId)
        {
            var inventarios = await _inventarioServicio.GetByLibroIdAsync(libroId);
            return Ok(inventarios);
        }
    }
}

