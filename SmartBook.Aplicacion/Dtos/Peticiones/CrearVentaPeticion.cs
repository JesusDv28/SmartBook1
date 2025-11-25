namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record CrearVentaPeticion(
        string NumeroReciboPago,
        int ClienteId,
        int UsuarioId,
        string? Observaciones,
        List<CrearDetalleVentaPeticion> Detalles
    );
}
