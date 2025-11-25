using Microsoft.EntityFrameworkCore;
using SmartBook.Dominio.Entidades;

namespace SmartBook.Persistencia.Data
{
    public class SmartBookDbContext : DbContext
    {
        public SmartBookDbContext(DbContextOptions<SmartBookDbContext> options)
            : base(options)
        {
        }

        public DbSet<Libro> Libros { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<DetalleVenta> DetallesVenta { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Rol> Roles { get; set; }
        public DbSet<RolUsuario> RolUsuario { get; set; }
        public DbSet<Ingreso> Ingresos { get; set; }
        public DbSet<Inventario> Inventarios { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<RolUsuario>()
                .HasKey(ru => new { ru.UsuarioId, ru.RolId });

            modelBuilder.Entity<RolUsuario>()
                .HasOne(ru => ru.Usuario)
                .WithMany(u => u.RolUsuarios)
                .HasForeignKey(ru => ru.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolUsuario>()
                .HasOne(ru => ru.Rol)
                .WithMany(r => r.RolUsuarios)
                .HasForeignKey(ru => ru.RolId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Identificacion)
                .IsUnique();

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Identificacion)
                .IsUnique();

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Email)
                .IsUnique();

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Celular)
                .IsUnique();

            modelBuilder.Entity<Libro>()
                .HasIndex(l => new { l.Nombre, l.Nivel, l.Tipo, l.Edicion })
                .IsUnique();

          
            modelBuilder.Entity<Inventario>()
                .HasIndex(i => new { i.LibroId, i.Lote })
                .IsUnique();

            modelBuilder.Entity<Inventario>()
                .HasOne(i => i.Libro)
                .WithMany()
                .HasForeignKey(i => i.LibroId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Ingreso>()
                .HasOne(i => i.Libro)
                .WithMany()
                .HasForeignKey(i => i.LibroId);

            modelBuilder.Entity<Ingreso>()
                .Ignore(i => i.FechaActualizacion);

          
            modelBuilder.Entity<Venta>()
                .HasOne(v => v.Cliente)
                .WithMany()
                .HasForeignKey(v => v.ClienteId);

            modelBuilder.Entity<Venta>()
                .HasOne(v => v.Usuario)
                .WithMany()
                .HasForeignKey(v => v.UsuarioId);

            modelBuilder.Entity<Venta>()
                .HasMany(v => v.Detalles)
                .WithOne(d => d.Venta)
                .HasForeignKey(d => d.VentaId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Venta>()
                .Ignore(v => v.FechaActualizacion);

            modelBuilder.Entity<DetalleVenta>()
                .HasOne(d => d.Libro)
                .WithMany()
                .HasForeignKey(d => d.LibroId);

            modelBuilder.Entity<DetalleVenta>()
                .Ignore(d => d.FechaActualizacion);
        }
    }
}
