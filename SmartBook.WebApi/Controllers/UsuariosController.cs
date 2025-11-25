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
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioServicio _usuarioServicio;
        private readonly ILogger<UsuariosController> _logger;

        public UsuariosController(IUsuarioServicio usuarioServicio, ILogger<UsuariosController> logger)
        {
            _usuarioServicio = usuarioServicio;
            _logger = logger;
        }

        /// <summary>
        /// Crear un nuevo usuario
        /// </summary>
        /// <remarks>
        /// Crea un nuevo usuario en el sistema. Al crear la cuenta:
        /// 1. Se genera un token de confirmación válido por 1 hora
        /// 2. Se envía un correo electrónico con un enlace para confirmar el correo
        /// 3. El usuario debe hacer clic en el enlace para activar su cuenta
        /// 4. Después de confirmar, se envía otro correo confirmando la creación exitosa
        /// 
        /// **Requisitos:**
        /// - Solo usuarios con rol Administrador pueden crear usuarios
        /// - El correo debe ser institucional (@cecar.edu.co)
        /// - La contraseña debe tener al menos 8 caracteres
        /// </remarks>
        /// <param name="dto">Datos del usuario a crear</param>
        /// <returns>Usuario creado (sin confirmar aún)</returns>
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        public async Task<ActionResult<UsuarioDto>> Create([FromBody] CrearUsuarioPeticion dto)
        {
            try
            {
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                var usuario = await _usuarioServicio.CreateAsync(dto, baseUrl);

                _logger.LogInformation("Usuario creado por Admin {AdminId}: {Email}",
                    User.FindFirstValue("UserId"), usuario.Email);

                return CreatedAtAction(nameof(GetById), new { id = usuario.Id }, usuario);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                _logger.LogWarning("Error al crear usuario: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Iniciar sesión y obtener token JWT
        /// </summary>
        /// <remarks>
        /// Este endpoint permite autenticarse y obtener un token JWT que se usará para acceder a los demás endpoints protegidos.
        /// </remarks>
        /// <param name="dto">Credenciales de acceso (email y contraseña)</param>
        /// <returns>Token JWT y información del usuario</returns>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginRespuesta>> Login([FromBody] LoginPeticion dto)
        {
            try
            {
                var response = await _usuarioServicio.LoginAsync(dto);
                return Ok(response);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Confirmar correo electrónico
        /// </summary>
        /// <remarks>
        /// Confirma el correo electrónico del usuario usando el token recibido por email.
        /// </remarks>
        /// <param name="token">Token de confirmación recibido por correo electrónico</param>
        /// <returns>Mensaje de confirmación exitosa</returns>
        [HttpGet("confirmar-email")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail([FromQuery] string token)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(token))
                {
                    return BadRequest(new { message = "El token de confirmación es requerido." });
                }

                var decodedToken = Uri.UnescapeDataString(token);

                _logger.LogInformation("Intento de confirmación de email con token: {TokenLength} caracteres", decodedToken.Length);

                await _usuarioServicio.ConfirmEmailAsync(decodedToken);
                return Ok(new { message = "Correo electrónico confirmado exitosamente. Su cuenta ha sido activada." });
            }
            catch (ExcepcionReglaNegocio ex)
            {
                _logger.LogWarning("Error al confirmar email: {Message}", ex.Message);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al confirmar email");
                return StatusCode(500, new { message = "Error interno al procesar la confirmación de correo." });
            }
        }

        /// <summary>
        /// Solicitar restablecimiento de contraseña
        /// </summary>
        /// <remarks>
        /// Solicita el restablecimiento de contraseña. Si el correo existe en el sistema:
        /// 1. Se genera un token de restablecimiento válido por 1 hora
        /// 2. Se envía un correo electrónico con el token y las instrucciones
        /// 3. El usuario debe usar el token para restablecer su contraseña
        /// 4. Después de restablecer, se envía un correo de notificación
        /// 
        /// **Seguridad:** Por seguridad, siempre se devuelve el mismo mensaje, incluso si el correo no existe.
        /// </remarks>
        /// <param name="dto">Email del usuario que solicita el restablecimiento</param>
        /// <returns>Mensaje de confirmación (siempre el mismo por seguridad)</returns>
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> RequestPasswordReset([FromBody] RestablecerContraseñaPeticion dto)
        {
            try
            {
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                await _usuarioServicio.RequestPasswordResetAsync(dto, baseUrl);
                return Ok(new { message = "Si el correo existe, se ha enviado un enlace para restablecer la contraseña." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al solicitar reset de contraseña");
                return StatusCode(500, new { message = "Error interno del servidor." });
            }
        }

        /// <summary>
        /// Confirmar restablecimiento de contraseña
        /// </summary>
        /// <remarks>
        /// Restablece la contraseña del usuario usando el token recibido por correo electrónico.
        /// </remarks>
        /// <param name="dto">Token y nueva contraseña</param>
        /// <returns>Mensaje de confirmación de restablecimiento exitoso</returns>
        [HttpPost("confirmar-reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ConfirmarResetContraseñaPeticion dto)
        {
            try
            {
                await _usuarioServicio.ResetPasswordAsync(dto);
                return Ok(new { message = "Contraseña restablecida exitosamente." });
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<UsuarioResumenDto>>> Search([FromQuery] string? nombres, [FromQuery] int? rolId)
        {
            var usuarios = await _usuarioServicio.SearchAsync(nombres, rolId);
            return Ok(usuarios);
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<ActionResult<UsuarioDto>> GetById(int id)
        {
            var usuario = await _usuarioServicio.GetByIdAsync(id);
            if (usuario == null)
            {
                return NotFound();
            }
            return Ok(usuario);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Administrador")]
        public async Task<ActionResult<UsuarioDto>> Update(int id, [FromBody] ActualizarUsuarioPeticion dto)
        {
            try
            {
                var userIdClaim = User.FindFirstValue("UserId");
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var currentUserId))
                {
                    return Unauthorized(new { message = "Usuario no válido." });
                }

                var usuario = await _usuarioServicio.UpdateAsync(id, dto, currentUserId);
                return Ok(usuario);
            }
            catch (ExcepcionReglaNegocio ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
