using Microsoft.EntityFrameworkCore.Storage;
using SmartBook.Persistencia.Data;
using SmartBook.Persistencia.Repositorios.Interfaces;

namespace SmartBook.Persistencia.Repositorios
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly SmartBookDbContext _context;
        private IDbContextTransaction? _transaction;
        private IClienteRepositorio? _clientes;
        private IUsuarioRepositorio? _usuarios;
        private ILibroRepositorio? _libros;
        private IIngresoRepositorio? _ingresos;
        private IVentaRepositorio? _ventas;
        private IInventarioRepositorio? _inventarios;
        private IRolRepositorio? _roles;

        public UnitOfWork(SmartBookDbContext context)
        {
            _context = context;
        }

        public IClienteRepositorio Clientes => _clientes ??= new ClienteRepositorio(_context);
        public IUsuarioRepositorio Usuarios => _usuarios ??= new UsuarioRepositorio(_context);
        public ILibroRepositorio Libros => _libros ??= new LibroRepositorio(_context);
        public IIngresoRepositorio Ingresos => _ingresos ??= new IngresoRepositorio(_context);
        public IVentaRepositorio Ventas => _ventas ??= new VentaRepositorio(_context);
        public IInventarioRepositorio Inventarios => _inventarios ??= new InventarioRepositorio(_context);
        public IRolRepositorio Roles => _roles ??= new RolRepositorio(_context);

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task BeginTransactionAsync()
        {
            _transaction = await _context.Database.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.CommitAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public async Task RollbackTransactionAsync()
        {
            if (_transaction != null)
            {
                await _transaction.RollbackAsync();
                await _transaction.DisposeAsync();
                _transaction = null;
            }
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
    }
}

