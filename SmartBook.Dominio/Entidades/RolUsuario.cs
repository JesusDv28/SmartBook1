namespace SmartBook.Dominio.Entidades
{
    public class RolUsuario
    {
        public int UsuarioId { get; set; }
        public Usuario Usuario { get; set; }

        public int RolId { get; set; }
        public Rol Rol { get; set; }

        public DateTime FechaAsignacion { get; set; }
    }
}