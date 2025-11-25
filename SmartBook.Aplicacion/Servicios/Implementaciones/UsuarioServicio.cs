using System.Security.Cryptography;
using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;
using SmartBook.Aplicacion.Extensions;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Aplicacion.Validadores;
using SmartBook.Dominio.Entidades;
using SmartBook.Dominio.Excepciones;
using SmartBook.Persistencia.Repositorios.Interfaces;
using Microsoft.Extensions.Logging;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class UsuarioServicio : IUsuarioServicio
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordService _passwordService;
        private readonly IJwtService _jwtService;
        private readonly IEmailService _emailService;
        private readonly ILogger<UsuarioServicio> _logger;

        public UsuarioServicio(
            IUnitOfWork unitOfWork,
            IPasswordService passwordService,
            IJwtService jwtService,
            IEmailService emailService,
            ILogger<UsuarioServicio> logger)
        {
            _unitOfWork = unitOfWork;
            _passwordService = passwordService;
            _jwtService = jwtService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<UsuarioDto> CreateAsync(CrearUsuarioPeticion dto, string baseUrl)
        {
            var identificacionLimpia = ValidationHelper.CleanIdentification(dto.Identificacion);
            if (string.IsNullOrWhiteSpace(identificacionLimpia))
            {
                throw new ExcepcionReglaNegocio("La identificación es requerida.");
            }
            if (!ValidationHelper.IsValidColombianId(identificacionLimpia))
            {
                throw new ExcepcionReglaNegocio("La identificación no es válida. Debe ser una cédula colombiana válida (6-10 dígitos, solo números).");
            }

            if (string.IsNullOrWhiteSpace(dto.Nombres))
            {
                throw new ExcepcionReglaNegocio("Los nombres son requeridos.");
            }
            if (!ValidationHelper.IsValidName(dto.Nombres))
            {
                throw new ExcepcionReglaNegocio("Los nombres solo pueden contener letras, espacios y los caracteres especiales permitidos (guiones, apóstrofes, puntos). Mínimo 2 caracteres, máximo 200.");
            }

            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                throw new ExcepcionReglaNegocio("El correo electrónico es requerido.");
            }
            if (!ValidationHelper.IsValidInstitutionalEmail(dto.Email))
            {
                throw new ExcepcionReglaNegocio("Solo se aceptan correos institucionales de CECAR (@cecar.edu.co o @cecar).");
            }

            if (string.IsNullOrWhiteSpace(dto.Contrasena))
            {
                throw new ExcepcionReglaNegocio("La contraseña es requerida.");
            }
            if (!ValidationHelper.IsValidPassword(dto.Contrasena))
            {
                throw new ExcepcionReglaNegocio("La contraseña no cumple con los requisitos. Debe tener al menos 8 caracteres, una mayúscula, una minúscula, un número y un carácter especial.");
            }

            var existeIdentificacion = await _unitOfWork.Usuarios.ExistsAsync(u => u.Identificacion.ToLower() == identificacionLimpia.ToLower());
            if (existeIdentificacion)
            {
                throw new ExcepcionReglaNegocio("Ya existe un usuario con esta identificación.");
            }
            var existeEmail = await _unitOfWork.Usuarios.ExistsAsync(u => u.Email.ToLower() == dto.Email.ToLowerInvariant().Trim());
            if (existeEmail)
            {
                throw new ExcepcionReglaNegocio("Ya existe un usuario con este correo electrónico.");
            }

            var usuario = new Usuario
            {
                Identificacion = identificacionLimpia,
                Nombres = dto.Nombres.RemoveAccents().Sanitize(),
                Email = dto.Email.ToLowerInvariant().Trim(),
                ContrasenaHash = _passwordService.HashPassword(dto.Contrasena),
                EmailConfirmado = false,
                Activo = true,
                TokenConfirmacion = GenerateToken(),
                TokenConfirmacionExpiracion = DateTime.UtcNow.AddHours(1),
                FechaCreacion = DateTime.UtcNow
            };

            if (dto.RolIds != null && dto.RolIds.Any())
            {
                foreach (var rolId in dto.RolIds)
                {
                    var rol = await _unitOfWork.Roles.GetByIdAsync(rolId);
                    if (rol == null)
                    {
                        throw new ExcepcionReglaNegocio($"El rol con ID {rolId} no existe.");
                    }

                    usuario.RolUsuarios.Add(new RolUsuario
                    {
                        RolId = rolId,
                        FechaAsignacion = DateTime.UtcNow
                    });
                }
            }
            else
            {
                throw new ExcepcionReglaNegocio("Debe asignar al menos un rol al usuario.");
            }

            await _unitOfWork.Usuarios.AddAsync(usuario);
            await _unitOfWork.SaveChangesAsync();

            await _emailService.SendEmailConfirmationAsync(usuario.Email, usuario.TokenConfirmacion, baseUrl);

            _logger.LogInformation("Usuario creado: {Email}", usuario.Email);

            usuario = await _unitOfWork.Usuarios.GetByIdAsync(usuario.Id);

            return new UsuarioDto(
                usuario.Id,
                usuario.Identificacion,
                usuario.Nombres,
                usuario.Email,
                usuario.RolUsuarios.Select(ru => ru.Rol.Nombre).ToList(),
                usuario.Activo,
                usuario.EmailConfirmado,
                usuario.FechaCreacion
            );
        }

        public async Task<LoginRespuesta> LoginAsync(LoginPeticion dto)
        {
            var usuario = await _unitOfWork.Usuarios.GetByEmailAsync(dto.Email);
            if (usuario == null || !_passwordService.VerifyPassword(dto.Contrasena, usuario.ContrasenaHash))
            {
                throw new ExcepcionReglaNegocio("Credenciales inválidas.");
            }

            if (!usuario.EmailConfirmado)
            {
                throw new ExcepcionReglaNegocio("Debe confirmar su correo electrónico antes de iniciar sesión.");
            }

            if (!usuario.Activo)
            {
                throw new ExcepcionReglaNegocio("Su cuenta está inactiva. Contacte al administrador.");
            }

            var rolesDelUsuario = usuario.RolUsuarios?.Select(ru => ru.Rol?.Nombre).Where(n => n != null).ToList() ?? new List<string?>();
            _logger.LogInformation("=== LOGIN EXITOSO ===");
            _logger.LogInformation("Usuario: {Email}, ID: {Id}", usuario.Email, usuario.Id);
            _logger.LogInformation("Cantidad de RolUsuarios: {Count}", usuario.RolUsuarios?.Count ?? 0);
            _logger.LogInformation("Roles del usuario en BD: {Roles}", string.Join(", ", rolesDelUsuario));
            
            if (usuario.RolUsuarios == null || usuario.RolUsuarios.Count == 0)
            {
                _logger.LogError("⚠️ ERROR CRÍTICO: El usuario {Email} NO tiene roles cargados desde la BD!", usuario.Email);
                throw new ExcepcionReglaNegocio("El usuario no tiene roles asignados. Contacte al administrador.");
            }
            
            foreach (var rolUsuario in usuario.RolUsuarios)
            {
                if (rolUsuario.Rol == null)
                {
                    _logger.LogError("⚠️ ERROR: RolUsuario tiene RolId {RolId} pero la relación Rol no está cargada!", rolUsuario.RolId);
                }
                else
                {
                    _logger.LogInformation("Rol cargado: {RolNombre} (ID: {RolId})", rolUsuario.Rol.Nombre, rolUsuario.Rol.Id);
                }
            }

            var token = _jwtService.GenerateToken(usuario);
            _logger.LogInformation("Token JWT generado exitosamente para usuario: {Email}", usuario.Email);

            return new LoginRespuesta(
                token,
                DateTime.UtcNow.AddHours(1),
                new UsuarioResumenDto(
                    usuario.Id,
                    usuario.Identificacion,
                    usuario.Nombres,
                    usuario.Email,
                    usuario.RolUsuarios.Select(ru => ru.Rol.Nombre).ToList(),
                    usuario.Activo
                )
            );
        }

        public async Task ConfirmEmailAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ExcepcionReglaNegocio("El token de confirmación es requerido.");
            }

            var cleanToken = token.Trim();

            if (cleanToken.Contains('.') && cleanToken.Split('.').Length == 3)
            {
                throw new ExcepcionReglaNegocio("El token proporcionado es un token de autenticación (JWT). Debe usar el token de confirmación de email que recibió por correo electrónico al crear su cuenta.");
            }

            var usuario = await _unitOfWork.Usuarios.GetByTokenConfirmacionAsync(cleanToken);
            if (usuario == null)
            {
                throw new ExcepcionReglaNegocio("Token de confirmación inválido. Asegúrese de usar el token que recibió por correo electrónico al crear su cuenta, no el token de autenticación (JWT).");
            }

            usuario.EmailConfirmado = true;
            usuario.Activo = true;
            usuario.TokenConfirmacion = null;
            usuario.TokenConfirmacionExpiracion = null;
            usuario.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Usuarios.UpdateAsync(usuario);
            await _unitOfWork.SaveChangesAsync();

            _logger.LogInformation("Email confirmado: {Email}", usuario.Email);

            try
            {
                await _emailService.SendAccountCreatedConfirmationAsync(usuario.Email, usuario.Nombres);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar correo de bienvenida a {Email}. El email ya fue confirmado correctamente.", usuario.Email);
            }
        }

        public async Task RequestPasswordResetAsync(RestablecerContraseñaPeticion dto, string baseUrl)
        {
            var usuario = await _unitOfWork.Usuarios.GetByEmailAsync(dto.Email);
            if (usuario == null)
            {
                return;
            }

            usuario.TokenResetPassword = GenerateToken();
            usuario.TokenResetPasswordExpiracion = DateTime.UtcNow.AddHours(1);
            usuario.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Usuarios.UpdateAsync(usuario);
            await _unitOfWork.SaveChangesAsync();

            await _emailService.SendPasswordResetAsync(usuario.Email, usuario.TokenResetPassword, baseUrl);
            _logger.LogInformation("Solicitud de reset de contraseña: {Email}", usuario.Email);
        }

        public async Task ResetPasswordAsync(ConfirmarResetContraseñaPeticion dto)
        {
            var usuario = await _unitOfWork.Usuarios.GetByTokenResetPasswordAsync(dto.Token);
            if (usuario == null)
            {
                throw new ExcepcionReglaNegocio("Token de restablecimiento inválido.");
            }

            if (string.IsNullOrWhiteSpace(dto.NuevaContrasena))
            {
                throw new ExcepcionReglaNegocio("La nueva contraseña es requerida.");
            }

            if (!ValidationHelper.IsValidPassword(dto.NuevaContrasena))
            {
                throw new ExcepcionReglaNegocio("La contraseña no cumple con los requisitos. Debe tener al menos 8 caracteres, una mayúscula, una minúscula, un número y un carácter especial.");
            }

            
            if (_passwordService.VerifyPassword(dto.NuevaContrasena, usuario.ContrasenaHash))
            {
                throw new ExcepcionReglaNegocio("La nueva contraseña debe ser diferente a la contraseña actual.");
            }

            usuario.ContrasenaHash = _passwordService.HashPassword(dto.NuevaContrasena);
            usuario.TokenResetPassword = null;
            usuario.TokenResetPasswordExpiracion = null;
            usuario.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Usuarios.UpdateAsync(usuario);
            await _unitOfWork.SaveChangesAsync();

            await _emailService.SendPasswordResetConfirmationAsync(usuario.Email, usuario.Nombres);
            _logger.LogInformation("Contraseña restablecida: {Email}", usuario.Email);
        }

        public async Task<IEnumerable<UsuarioResumenDto>> SearchAsync(string? nombres, int? rolId)
        {
            var usuarios = await _unitOfWork.Usuarios.SearchAsync(nombres, rolId);

            return usuarios.Select(u => new UsuarioResumenDto(
                u.Id,
                u.Identificacion,
                u.Nombres,
                u.Email,
                u.RolUsuarios.Select(ru => ru.Rol.Nombre).ToList(),
                u.Activo
            ));
        }

        public async Task<UsuarioDto> UpdateAsync(int id, ActualizarUsuarioPeticion dto, int currentUserId)
        {
            var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
            if (usuario == null)
            {
                throw new ExcepcionReglaNegocio("Usuario no encontrado.");
            }

            var currentUser = await _unitOfWork.Usuarios.GetByIdAsync(currentUserId);
            if (currentUser == null)
            {
                throw new ExcepcionReglaNegocio("Usuario actual no encontrado.");
            }

            var currentUserRoles = currentUser.RolUsuarios.Select(r => r.Rol.Nombre).ToList();
            if (!currentUserRoles.Contains("Administrador"))
            {
                throw new ExcepcionReglaNegocio("Solo los administradores pueden editar usuarios.");
            }

            if (dto.RolIds != null && dto.RolIds.Any())
            {
                var rolesToAssign = await _unitOfWork.Roles.GetAllAsync();
                var adminRole = rolesToAssign.FirstOrDefault(r => r.Nombre == "Administrador");
                if (adminRole != null && dto.RolIds.Contains(adminRole.Id) && !currentUserRoles.Contains("Administrador"))
                {
                    throw new ExcepcionReglaNegocio("Solo los administradores pueden otorgar permisos de administrador.");
                }
            }

            if (!string.IsNullOrWhiteSpace(dto.Nombres))
            {
                if (!ValidationHelper.IsValidName(dto.Nombres))
                {
                    throw new ExcepcionReglaNegocio("Los nombres solo pueden contener letras, espacios y los caracteres especiales permitidos (guiones, apóstrofes, puntos). Mínimo 2 caracteres, máximo 200.");
                }
                usuario.Nombres = dto.Nombres.RemoveAccents().Sanitize();
            }

            if (!string.IsNullOrWhiteSpace(dto.Email))
            {
                if (!ValidationHelper.IsValidInstitutionalEmail(dto.Email))
                {
                    throw new ExcepcionReglaNegocio("Solo se aceptan correos institucionales de CECAR (@cecar.edu.co o @cecar).");
                }
                var emailNormalizado = dto.Email.ToLowerInvariant().Trim();
                if (usuario.Email != emailNormalizado)
                {
                    var existeEmail = await _unitOfWork.Usuarios.ExistsAsync(u => u.Email.ToLower() == emailNormalizado);
                    if (existeEmail)
                    {
                        throw new ExcepcionReglaNegocio("Ya existe un usuario con este correo electrónico.");
                    }
                }
                usuario.Email = emailNormalizado;
            }

            if (dto.RolIds != null)
            {
                usuario.RolUsuarios.Clear();

               
                foreach (var rolId in dto.RolIds)
                {
                    var rol = await _unitOfWork.Roles.GetByIdAsync(rolId);
                    if (rol == null)
                    {
                        throw new ExcepcionReglaNegocio($"Rol con ID {rolId} no encontrado.");
                    }

                    usuario.RolUsuarios.Add(new RolUsuario
                    {
                        RolId = rolId,
                        FechaAsignacion = DateTime.UtcNow
                    });
                }
            }

            if (dto.Activo.HasValue)
            {
                usuario.Activo = dto.Activo.Value;
            }

            usuario.FechaActualizacion = DateTime.UtcNow;
            await _unitOfWork.Usuarios.UpdateAsync(usuario);
            await _unitOfWork.SaveChangesAsync();

            usuario = await _unitOfWork.Usuarios.GetByIdAsync(usuario.Id);

            _logger.LogInformation("Usuario actualizado: {Id}", usuario.Id);

            return new UsuarioDto(
                usuario.Id,
                usuario.Identificacion,
                usuario.Nombres,
                usuario.Email,
                usuario.RolUsuarios.Select(ru => ru.Rol.Nombre).ToList(),
                usuario.Activo,
                usuario.EmailConfirmado,
                usuario.FechaCreacion
            );
        }

        public async Task<UsuarioDto?> GetByIdAsync(int id)
        {
            var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id);
            if (usuario == null) return null;

            return new UsuarioDto(
                usuario.Id,
                usuario.Identificacion,
                usuario.Nombres,
                usuario.Email,
                usuario.RolUsuarios.Select(ru => ru.Rol.Nombre).ToList(),
                usuario.Activo,
                usuario.EmailConfirmado,
                usuario.FechaCreacion
            );
        }

        private static string GenerateToken()
        {
            var randomBytes = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);
            return Convert.ToBase64String(randomBytes);
        }
    }
}
