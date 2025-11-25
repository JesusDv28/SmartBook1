using Microsoft.EntityFrameworkCore;
using SmartBook.Dominio.Entidades;
using SmartBook.Persistencia.Data;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Persistencia.Repositorios
{
    public class IngresoRepositorio : Repository<Ingreso>, IIngresoRepositorio
    {
        public IngresoRepositorio(SmartBookDbContext context) : base(context)
        {
        }

        public override async Task<Ingreso?> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(i => i.Libro)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<IEnumerable<Ingreso>> SearchAsync(DateTime? desde, DateTime? hasta, string? lote, int? libroId)
        {
            var query = _dbSet.Include(i => i.Libro).AsQueryable();

            if (desde.HasValue)
            {
                query = query.Where(i => i.Fecha >= desde.Value);
            }

            if (hasta.HasValue)
            {
                query = query.Where(i => i.Fecha <= hasta.Value);
            }

            if (!string.IsNullOrWhiteSpace(lote))
            {
                query = query.Where(i => i.Lote == lote);
            }

            if (libroId.HasValue)
            {
                query = query.Where(i => i.LibroId == libroId.Value);
            }

            return await query.OrderByDescending(i => i.Fecha).ToListAsync();
        }

        public async Task<string> GetNextLoteNumberAsync(int year)
        {
   
            var lote1 = await _dbSet
                .Where(i => i.Lote == $"{year}-1")
                .FirstOrDefaultAsync();

            var lote2 = await _dbSet
                .Where(i => i.Lote == $"{year}-2")
                .FirstOrDefaultAsync();

            if (lote1 == null && lote2 == null)
            {
                return $"{year}-1";
            }

         
            if (lote1 != null && lote2 == null)
            {
                return $"{year}-2";
            }

            if (lote2 != null)
            {
                return $"{year + 1}-1";
            }

            return $"{year}-1";
        }
    }
}
