using SmartBook.Dominio.Enumeraciones;

namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record CrearLibroPeticion(
        string Nombre,
        string Nivel,
        int Stock,
        TipoLibro Tipo,
        string Editorial,
        string Edicion
    );
}

