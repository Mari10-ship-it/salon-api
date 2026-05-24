namespace BeautySalon.API.Models;

public class AppointmentListItemDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int MasterId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string? ClientPhone { get; set; }
    public string MasterName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public DateTime AppointmentDateTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public class AdminStatsDto
{
    public int AppointmentsToday { get; set; }
    public int ClientsCount { get; set; }
    public string PopularService { get; set; } = "—";
    public decimal RevenueToday { get; set; }
    public decimal RevenueMonth { get; set; }
}

public class ClientListItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int VisitsCount { get; set; }
    public string RecentAppointments { get; set; } = string.Empty;
}

public class MasterListItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public string WorkSchedule { get; set; } = "10:00 — 20:00";
    public int? CategoryId { get; set; }
}

public class UpdateAppointmentStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public class ServiceUpsertRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public int ServiceGroupId { get; set; } = 4;
}

public class MasterUpsertRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Specialization { get; set; } = string.Empty;
    public string WorkSchedule { get; set; } = "10:00 — 20:00";
    public int CategoryId { get; set; } = 2;
}
