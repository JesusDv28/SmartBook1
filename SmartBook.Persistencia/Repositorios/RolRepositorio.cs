using Microsoft.EntityFrameworkCore;
using SmartBook.Dominio.Entidades;
using SmartBook.Persistencia.Data;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Persistencia.Repositorios
{
    public class RolRepositorio : Repository<Rol>, IRolRepositorio
    {
        public RolRepositorio(SmartBookDbContext context) : base(context)
        {
        }

        public async Task<Rol?> GetByNombreAsync(string nombre)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.Nombre.ToLower() == nombre.ToLower());
        }

        public new async Task<IEnumerable<Rol>> GetAllAsync()
        {
            return await _dbSet.ToListAsync();
        }
    }
}
