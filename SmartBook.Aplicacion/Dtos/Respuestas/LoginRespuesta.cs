namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record LoginRespuesta(
        string Token,
        DateTime Expiracion,
        UsuarioResumenDto Usuario
    );
}
