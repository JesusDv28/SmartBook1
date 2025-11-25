namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record UsuarioDto(
        int Id,
        string Identificacion,
        string Nombres,
        string Email,
        List<string> Roles,
        bool Activo,
        bool EmailConfirmado,
        DateTime FechaCreacion
    );
}

