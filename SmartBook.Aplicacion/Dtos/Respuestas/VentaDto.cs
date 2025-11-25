namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record VentaDto(
        int Id,
        string NumeroReciboPago,
        DateTime Fecha,
        int ClienteId,
        string ClienteNombre,
        int UsuarioId,
        string UsuarioNombre,
        string? Observaciones,
        decimal Total,
        List<DetalleVentaDto> Detalles
    );
}

