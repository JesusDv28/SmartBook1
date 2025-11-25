namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record ClienteResumenDto(
        int Id,
        string Identificacion,
        string Nombres,
        string Email
    );
}

