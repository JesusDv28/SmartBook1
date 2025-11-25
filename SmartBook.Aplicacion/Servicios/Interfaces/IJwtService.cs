using SmartBook.Dominio.Entidades;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface IJwtService
    {
        string GenerateToken(Usuario usuario);
    }
}

