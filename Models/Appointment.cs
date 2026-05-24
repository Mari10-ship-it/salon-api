using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautySalon.API.Models
{
    public class Appointment
    {
        [Key]
        public int Id { get; set; }

        // Внешний ключ для клиента
        public int ClientId { get; set; }
        [ForeignKey("ClientId")]
        public User Client { get; set; }

        // Внешний ключ для мастера
        public int MasterId { get; set; }
        [ForeignKey("MasterId")]
        public User Master { get; set; }

        // Внешний ключ для услуги
        public int ServiceId { get; set; }
        [ForeignKey("ServiceId")]
        public Service Service { get; set; }

        public DateTime AppointmentDateTime { get; set; }
        public string Status { get; set; } // "Scheduled", "Completed", "Cancelled"
        public DateTime CreatedAt { get; set; }
    }
}
