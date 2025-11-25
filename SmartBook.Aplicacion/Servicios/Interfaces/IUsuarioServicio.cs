using SmartBook.Aplicacion.Dtos.Peticiones;
using SmartBook.Aplicacion.Dtos.Respuestas;

namespace SmartBook.Aplicacion.Servicios.Interfaces
{
    public interface IUsuarioServicio
    {
        Task<UsuarioDto> CreateAsync(CrearUsuarioPeticion dto, string baseUrl);
        Task<LoginRespuesta> LoginAsync(LoginPeticion dto);
        Task ConfirmEmailAsync(string token);
        Task RequestPasswordResetAsync(RestablecerContraseñaPeticion dto, string baseUrl);
        Task ResetPasswordAsync(ConfirmarResetContraseñaPeticion dto);
        Task<IEnumerable<UsuarioResumenDto>> SearchAsync(string? nombres, int? rolId);
        Task<UsuarioDto> UpdateAsync(int id, ActualizarUsuarioPeticion dto, int currentUserId);
        Task<UsuarioDto?> GetByIdAsync(int id);
    }
}
