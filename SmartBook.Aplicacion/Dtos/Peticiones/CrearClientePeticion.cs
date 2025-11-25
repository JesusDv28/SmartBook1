namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record CrearClientePeticion(
        string Identificacion,
        string Nombres,
        string Email,
        string Celular,
        DateTime FechaNacimiento
    );
}

