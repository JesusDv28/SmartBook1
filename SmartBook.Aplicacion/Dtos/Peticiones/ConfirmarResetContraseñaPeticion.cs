namespace SmartBook.Aplicacion.Dtos.Peticiones
{
    public record ConfirmarResetContraseñaPeticion(
        string Token,
        string NuevaContrasena
    );
}

