using BeautySalon.API.Data;
using BeautySalon.API.Models;
using BeautySalon.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautySalon.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public UsersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("masters")]
    public async Task<ActionResult<IEnumerable<MasterListItemDto>>> GetMasters()
    {
        var masters = await _context.Users
            .Where(u => u.Role == "Master")
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var categories = await _context.Categories.ToListAsync();
        var result = masters.Select(m =>
        {
            var categoryId = MasterCategoryHelper.GetCategoryId(m);
            var categoryName = categories.FirstOrDefault(c => c.Id == categoryId)?.Name ?? "Услуги";
            return new MasterListItemDto
            {
                Id = m.Id,
                FullName = m.FullName,
                Phone = m.Phone,
                Specialization = categoryName,
                WorkSchedule = "10:00 — 20:00",
                CategoryId = categoryId
            };
        });

        return Ok(result);
    }

    [HttpGet("clients")]
    public async Task<ActionResult<IEnumerable<ClientListItemDto>>> GetClients()
    {
        var clients = await _context.Users
            .Where(u => u.Role == "Client")
            .ToListAsync();

        var appointments = await _context.Appointments
            .Include(a => a.Service)
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToListAsync();

        var result = clients.Select(c =>
        {
            var clientAppointments = appointments.Where(a => a.ClientId == c.Id).ToList();
            var recent = clientAppointments
                .Take(3)
                .Select(a => $"{a.AppointmentDateTime:dd.MM} {a.Service?.Name}")
                .ToList();

            return new ClientListItemDto
            {
                Id = c.Id,
                FullName = c.FullName,
                Phone = c.Phone,
                VisitsCount = clientAppointments.Count(a => a.Status != "Cancelled"),
                RecentAppointments = recent.Count == 0 ? "Нет записей" : string.Join("; ", recent)
            };
        });

        return Ok(result.OrderByDescending(x => x.VisitsCount));
    }

    [HttpPost("masters")]
    public async Task<ActionResult<MasterListItemDto>> CreateMaster([FromBody] MasterUpsertRequest request)
    {
        if (await _context.Users.AnyAsync(u => u.Username == request.Username))
            return BadRequest(new { message = "Логин уже занят" });

        var user = new User
        {
            Username = request.Username,
            FullName = request.FullName,
            Phone = request.Phone,
            PasswordHash = request.Password,
            Role = "Master"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new MasterListItemDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Phone = user.Phone,
            Specialization = request.Specialization,
            WorkSchedule = request.WorkSchedule,
            CategoryId = request.CategoryId
        });
    }

    [HttpDelete("masters/{id}")]
    public async Task<IActionResult> DeleteMaster(int id)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role == "Master");
        if (user == null)
            return NotFound();

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
