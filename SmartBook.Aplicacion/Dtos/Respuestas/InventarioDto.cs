namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record InventarioDto(
        int Id,
        int LibroId,
        string LibroNombre,
        string Lote,
        int UnidadesDisponibles,
        int UnidadesVendidas
    );
}

