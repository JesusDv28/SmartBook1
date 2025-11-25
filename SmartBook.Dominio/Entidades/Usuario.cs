namespace SmartBook.Dominio.Entidades
{
    public class Usuario : BaseEntity
    {
        public string Identificacion { get; set; }
        public string Nombres { get; set; }
        public string Email { get; set; }
        public string ContrasenaHash { get; set; }
        public bool Activo { get; set; }
        public bool EmailConfirmado { get; set; }
        public string? TokenConfirmacion { get; set; }
        public DateTime? TokenConfirmacionExpiracion { get; set; }
        public string? TokenResetPassword { get; set; }
        public DateTime? TokenResetPasswordExpiracion { get; set; }

        // Relación many-to-many con Roles
        public ICollection<RolUsuario> RolUsuarios { get; set; } = new List<RolUsuario>();
    }
}
