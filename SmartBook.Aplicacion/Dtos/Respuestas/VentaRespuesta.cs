namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record VentaRespuesta(
        int Id,
        string NumeroReciboPago,
        DateTime Fecha,
        int ClienteId,
        int UsuarioId,
        string? Observaciones,
        decimal Total,
        List<DetalleVentaRespuesta> Detalles
    );
}
