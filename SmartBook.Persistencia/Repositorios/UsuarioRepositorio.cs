using Microsoft.EntityFrameworkCore;
using SmartBook.Dominio.Entidades;
using SmartBook.Persistencia.Data;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Persistencia.Repositorios
{
    public class UsuarioRepositorio : Repository<Usuario>, IUsuarioRepositorio
    {
        public UsuarioRepositorio(SmartBookDbContext context) : base(context)
        {
        }

        public override async Task<Usuario?> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(u => u.RolUsuarios)
                    .ThenInclude(ru => ru.Rol)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<Usuario?> GetByEmailAsync(string email)
        {
            return await _dbSet
                .Include(u => u.RolUsuarios)
                    .ThenInclude(ru => ru.Rol)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<Usuario?> GetByIdentificacionAsync(string identificacion)
        {
            return await _dbSet
                .FirstOrDefaultAsync(u => u.Identificacion.ToLower() == identificacion.ToLower());
        }

        public async Task<Usuario?> GetByTokenConfirmacionAsync(string token)
        {
            return await _dbSet
                .Include(u => u.RolUsuarios)
                    .ThenInclude(ru => ru.Rol)
                .FirstOrDefaultAsync(u => u.TokenConfirmacion == token &&
                    u.TokenConfirmacionExpiracion.HasValue &&
                    u.TokenConfirmacionExpiracion.Value > DateTime.UtcNow);
        }

        public async Task<Usuario?> GetByTokenResetPasswordAsync(string token)
        {
            return await _dbSet
                .FirstOrDefaultAsync(u => u.TokenResetPassword == token &&
                    u.TokenResetPasswordExpiracion.HasValue &&
                    u.TokenResetPasswordExpiracion.Value > DateTime.UtcNow);
        }

        public async Task<IEnumerable<Usuario>> SearchAsync(string? nombres, int? rolId)
        {
            var query = _dbSet
                .Include(u => u.RolUsuarios)
                    .ThenInclude(ru => ru.Rol)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(nombres))
            {
                var nombresBusqueda = nombres.ToLowerInvariant().Trim();
                query = query.Where(u => u.Nombres.ToLower().Contains(nombresBusqueda));
            }

            if (rolId.HasValue)
            {
                query = query.Where(u => u.RolUsuarios.Any(ru => ru.RolId == rolId.Value));
            }

            return await query.ToListAsync();
        }
    }
}
