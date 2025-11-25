namespace SmartBook.Dominio.Entidades
{
    public class Rol : BaseEntity
    {
        public string Nombre { get; set; }
        public string? Descripcion { get; set; }

        public ICollection<RolUsuario> RolUsuarios { get; set; } = new List<RolUsuario>();
    }
}