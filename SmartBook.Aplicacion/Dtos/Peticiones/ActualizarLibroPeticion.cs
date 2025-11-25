using SmartBook.Dominio.Enumeraciones;

namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record ActualizarLibroPeticion(
        string Nombre,
        string Nivel,
        TipoLibro Tipo,
        string Editorial,
        string Edicion,
        int? Stock
    );
}
