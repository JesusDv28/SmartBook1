using Microsoft.EntityFrameworkCore;
using SmartBook.Dominio.Entidades;
using SmartBook.Persistencia.Data;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Persistencia.Repositorios
{
    public class VentaRepositorio : Repository<Venta>, IVentaRepositorio
    {
        public VentaRepositorio(SmartBookDbContext context) : base(context)
        {
        }

        public async Task<Venta?> GetWithDetailsAsync(int id)
        {
            return await _dbSet
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Detalles)
                    .ThenInclude(d => d.Libro)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<IEnumerable<Venta>> SearchAsync(DateTime? desde, DateTime? hasta, string? clienteIdentificacion, int? libroId)
        {
            var query = _dbSet
                .Include(v => v.Cliente)
                .Include(v => v.Usuario)
                .Include(v => v.Detalles)
                    .ThenInclude(d => d.Libro)
                .AsQueryable();

            if (desde.HasValue)
            {
                query = query.Where(v => v.Fecha >= desde.Value);
            }

            if (hasta.HasValue)
            {
                query = query.Where(v => v.Fecha <= hasta.Value);
            }

            if (!string.IsNullOrWhiteSpace(clienteIdentificacion))
            {
                query = query.Where(v => v.Cliente != null && v.Cliente.Identificacion.ToLower() == clienteIdentificacion.ToLower());
            }

            if (libroId.HasValue)
            {
                query = query.Where(v => v.Detalles.Any(d => d.LibroId == libroId.Value));
            }

            return await query.OrderByDescending(v => v.Fecha).ToListAsync();
        }
    }
}
