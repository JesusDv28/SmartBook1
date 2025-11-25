namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record ActualizarClientePeticion(
        string Nombres,
        string Email,
        string Celular,
        DateTime FechaNacimiento
    );
}

