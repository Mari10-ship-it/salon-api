using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautySalon.API.Models;

[Table("Master")]
public class SalonMaster
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Post { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
}
