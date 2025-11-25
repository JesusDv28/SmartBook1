namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record ClienteRespuesta(
        int Id,
        string Identificacion,
        string Nombres,
        string Email,
        string Celular,
        DateTime FechaNacimiento
    );
}

