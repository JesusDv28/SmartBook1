using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SmartBook.Aplicacion.Options;
using SmartBook.Aplicacion.Servicios.Interfaces;
using SmartBook.Dominio.Entidades;

namespace SmartBook.Aplicacion.Servicios.Implementaciones
{
    public class JwtService : IJwtService
    {
        private readonly JwtOptions _jwtOptions;

        public JwtService(IOptions<JwtOptions> jwtOptions)
        {
            _jwtOptions = jwtOptions.Value ?? throw new InvalidOperationException("JWT Options not configured");
            
            if (string.IsNullOrEmpty(_jwtOptions.Key))
            {
                throw new InvalidOperationException("JWT Key not configured");
            }
            if (string.IsNullOrEmpty(_jwtOptions.Issuer))
            {
                throw new InvalidOperationException("JWT Issuer not configured");
            }
            if (string.IsNullOrEmpty(_jwtOptions.Audience))
            {
                throw new InvalidOperationException("JWT Audience not configured");
            }
            
            System.Diagnostics.Debug.WriteLine($"JwtService inicializado - Issuer: {_jwtOptions.Issuer}, Audience: {_jwtOptions.Audience}, Key length: {_jwtOptions.Key.Length}");
        }

        public string GenerateToken(Usuario usuario)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Identificacion),
                new Claim("UserId", usuario.Id.ToString())
            };

            var rolesAgregados = new List<string>();
            foreach (var rolUsuario in usuario.RolUsuarios)
            {
                var nombreRol = rolUsuario.Rol?.Nombre ?? "SinNombre";
                claims.Add(new Claim(ClaimTypes.Role, nombreRol));
                claims.Add(new Claim("Rol", nombreRol));
                rolesAgregados.Add(nombreRol);
            }

            if (rolesAgregados.Count == 0)
            {
                throw new InvalidOperationException($"El usuario {usuario.Email} no tiene roles asignados. No se puede generar un token válido.");
            }

            var expiresMinutes = _jwtOptions.ExpiresMinutes > 0 ? _jwtOptions.ExpiresMinutes : 60;
            var token = new JwtSecurityToken(
                issuer: _jwtOptions.Issuer,
                audience: _jwtOptions.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
                signingCredentials: credentials
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
            
            System.Diagnostics.Debug.WriteLine($"Token generado con {rolesAgregados.Count} roles: {string.Join(", ", rolesAgregados)}");
            
            return tokenString;
        }
    }
}

