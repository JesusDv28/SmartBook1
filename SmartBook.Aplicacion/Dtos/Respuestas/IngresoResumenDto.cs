namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record IngresoResumenDto(
        int Id,
        DateTime Fecha,
        string LibroNombre,
        string Lote,
        int Unidades,
        decimal ValorCompra,
        decimal ValorVentaPublico
    );
}

