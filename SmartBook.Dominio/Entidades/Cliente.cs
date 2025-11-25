namespace SmartBook.Dominio.Entidades
{
    public class Cliente : BaseEntity
    {
        public string Identificacion { get; set; }
        public string Nombres { get; set; }
        public string Email { get; set; }
        public string Celular { get; set; }
        public DateTime FechaNacimiento { get; set; }
    }
}