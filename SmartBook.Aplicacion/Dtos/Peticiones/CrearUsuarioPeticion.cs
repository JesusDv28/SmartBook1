namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record CrearUsuarioPeticion(
        string Identificacion,
        string Nombres,
        string Email,
        string Contrasena,
        List<int> RolIds
    );
}
