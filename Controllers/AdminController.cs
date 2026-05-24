using BeautySalon.API.Data;
using BeautySalon.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautySalon.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var todayAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a => a.AppointmentDateTime.Date == today &&
                        a.Status != "Cancelled")
            .ToListAsync();

        var monthAppointments = await _context.Appointments
            .Include(a => a.Service)
            .Where(a => a.AppointmentDateTime >= monthStart &&
                        a.Status != "Cancelled")
            .ToListAsync();

        var popular = await _context.Appointments
            .Include(a => a.Service)
            .Where(a => a.Status != "Cancelled")
            .GroupBy(a => a.Service!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .FirstOrDefaultAsync();

        var clientsCount = await _context.Users.CountAsync(u => u.Role == "Client");

        return Ok(new AdminStatsDto
        {
            AppointmentsToday = todayAppointments.Count,
            ClientsCount = clientsCount,
            PopularService = popular?.Name ?? "—",
            RevenueToday = todayAppointments.Sum(a => a.Service?.Price ?? 0),
            RevenueMonth = monthAppointments.Sum(a => a.Service?.Price ?? 0)
        });
    }
}
