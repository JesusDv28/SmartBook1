namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record RolDto(
        int Id,
        string Nombre,
        string? Descripcion,
        DateTime FechaCreacion,
        DateTime? FechaActualizacion
    );
}

