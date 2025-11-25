namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record CrearDetalleVentaPeticion(
        int LibroId,
        string Lote,
        int Unidades
    );
}
