using Microsoft.EntityFrameworkCore;
using SmartBook.Dominio.Entidades;
using SmartBook.Persistencia.Data;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Persistencia.Repositorios
{
    public class ClienteRepositorio : Repository<Cliente>, IClienteRepositorio
    {
        public ClienteRepositorio(SmartBookDbContext context) : base(context)
        {
        }

        public async Task<Cliente?> GetByIdentificacionAsync(string identificacion)
        {
            return await _dbSet.FirstOrDefaultAsync(c => c.Identificacion.ToLower() == identificacion.ToLower());
        }

        public async Task<IEnumerable<Cliente>> SearchAsync(string? nombres)
        {
            var query = _dbSet.AsQueryable();

            if (!string.IsNullOrWhiteSpace(nombres))
            {
                var nombresBusqueda = nombres.ToLowerInvariant().Trim();
                query = query.Where(c => c.Nombres.ToLower().Contains(nombresBusqueda));
            }

            return await query.ToListAsync();
        }
    }
}