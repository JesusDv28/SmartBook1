namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record DetalleVentaRespuesta(
        int LibroId,
        string LibroNombre,
        string Lote,
        int Unidades,
        decimal ValorUnitario,
        decimal Subtotal
    );
}
