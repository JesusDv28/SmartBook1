namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record DetalleVentaDto(
        int Id,
        int LibroId,
        string LibroNombre,
        string Lote,
        int Unidades,
        decimal ValorUnitario,
        decimal Subtotal
    );
}

