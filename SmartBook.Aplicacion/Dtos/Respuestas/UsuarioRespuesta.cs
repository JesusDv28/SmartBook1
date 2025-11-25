namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record UsuarioRespuesta(
        int Id,
        string Identificacion,
        string Nombres,
        string Email,
        List<string> Roles,
        bool Activo
    );
}
