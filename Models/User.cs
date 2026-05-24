using System.ComponentModel.DataAnnotations;


namespace BeautySalon.API.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; } // 🔐 Здесь будем хранить хэш пароля
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Role { get; set; } // "Admin", "Master", "Client"


        public ICollection<Appointment> Appointments { get; set; }
    }
}
