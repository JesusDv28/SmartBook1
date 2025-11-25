namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record ActualizarUsuarioPeticion(
        string? Nombres,
        string? Email,
        List<int>? RolIds,
        bool? Activo
    );
}
