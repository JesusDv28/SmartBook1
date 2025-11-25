namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record VentaResumenDto(
        int Id,
        string NumeroReciboPago,
        DateTime Fecha,
        string ClienteNombre,
        decimal Total
    );
}

