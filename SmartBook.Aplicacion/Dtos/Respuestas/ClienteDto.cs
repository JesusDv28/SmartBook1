namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record ClienteDto(
        int Id,
        string Identificacion,
        string Nombres,
        string Email,
        string Celular,
        DateTime FechaNacimiento
    );
}