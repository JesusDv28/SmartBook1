namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record UsuarioResumenDto(
        int Id,
        string Identificacion,
        string Nombres,
        string Email,
        List<string> Roles,
        bool Activo
    );
}

