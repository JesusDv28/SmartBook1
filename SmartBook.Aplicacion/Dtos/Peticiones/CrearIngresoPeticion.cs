namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record CrearIngresoPeticion(
        DateTime Fecha,
        int LibroId,
        string Lote,
        int Unidades,
        decimal ValorCompra,
        decimal ValorVentaPublico
    );
}
