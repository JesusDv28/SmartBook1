namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record IngresoDto(
        int Id,
        DateTime Fecha,
        int LibroId,
        string LibroNombre,
        string Lote,
        int Unidades,
        decimal ValorCompra,
        decimal ValorVentaPublico
    );
}

