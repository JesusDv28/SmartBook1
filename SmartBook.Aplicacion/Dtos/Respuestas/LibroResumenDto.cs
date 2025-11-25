using SmartBook.Dominio.Enumeraciones;

namespace SmartBook.Aplicacion.Dtos.Respuestas
{
    public record LibroResumenDto(
        int Id,
        string Nombre,
        string Nivel,
        int Stock,
        TipoLibro Tipo,
        string Editorial,
        string Edicion
    );
}

