namespace SmartBook.Persistencia.Repositorios.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IClienteRepositorio Clientes { get; }
        IUsuarioRepositorio Usuarios { get; }
        ILibroRepositorio Libros { get; }
        IIngresoRepositorio Ingresos { get; }
        IVentaRepositorio Ventas { get; }
        IInventarioRepositorio Inventarios { get; }
        IRolRepositorio Roles { get; }

        Task<int> SaveChangesAsync();
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}

