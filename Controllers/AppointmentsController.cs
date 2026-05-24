using BeautySalon.API.Data;
using BeautySalon.API.Models;
using BeautySalon.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautySalon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AppointmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private IQueryable<Appointment> AppointmentsQuery()
        {
            return _context.Appointments
                .Include(a => a.Client)
                .Include(a => a.Master)
                .Include(a => a.Service)
                    .ThenInclude(s => s!.ServiceGroup)
                        .ThenInclude(g => g!.Category);
        }

        private static AppointmentListItemDto MapToDto(Appointment a) => new()
        {
            Id = a.Id,
            ClientId = a.ClientId,
            MasterId = a.MasterId,
            ClientName = a.Client?.FullName ?? "—",
            ClientPhone = a.Client?.Phone,
            MasterName = a.Master?.FullName ?? "—",
            ServiceName = a.Service?.Name ?? "—",
            CategoryName = a.Service?.ServiceGroup?.Category?.Name ?? "—",
            CategoryId = a.Service?.ServiceGroup?.CategoryId ?? 0,
            AppointmentDateTime = a.AppointmentDateTime,
            Status = a.Status,
            Price = a.Service?.Price ?? 0
        };

        // GET: api/appointments
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AppointmentListItemDto>>> GetAppointments(
            [FromQuery] DateTime? date,
            [FromQuery] string? period,
            [FromQuery] string? search,
            [FromQuery] int? masterId,
            [FromQuery] int? categoryId,
            [FromQuery] string? status)
        {
            var query = AppointmentsQuery();

            if (masterId.HasValue)
                query = query.Where(a => a.MasterId == masterId.Value);

            if (categoryId.HasValue)
                query = query.Where(a => a.Service!.ServiceGroup!.CategoryId == categoryId.Value);

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(a =>
                    (a.Client != null && a.Client.FullName.ToLower().Contains(term)) ||
                    (a.Service != null && a.Service.Name.ToLower().Contains(term)) ||
                    (a.Master != null && a.Master.FullName.ToLower().Contains(term)));
            }

            if (date.HasValue)
            {
                var day = date.Value.Date;
                query = query.Where(a => a.AppointmentDateTime.Date == day);
            }
            else if (!string.IsNullOrWhiteSpace(period))
            {
                var today = DateTime.Today;
                query = period.ToLower() switch
                {
                    "tomorrow" => query.Where(a => a.AppointmentDateTime.Date == today.AddDays(1)),
                    "week" => query.Where(a => a.AppointmentDateTime.Date >= today &&
                                               a.AppointmentDateTime.Date < today.AddDays(7)),
                    _ => query.Where(a => a.AppointmentDateTime.Date == today)
                };
            }

            var entities = await query
                .OrderBy(a => a.AppointmentDateTime)
                .ToListAsync();

            return Ok(entities.Select(MapToDto));
        }

        // GET: api/appointments/client/5
        [HttpGet("client/{clientId}")]
        public async Task<ActionResult<IEnumerable<AppointmentListItemDto>>> GetClientAppointments(int clientId)
        {
            var entities = await AppointmentsQuery()
                .Where(a => a.ClientId == clientId)
                .OrderByDescending(a => a.AppointmentDateTime)
                .ToListAsync();

            return Ok(entities.Select(MapToDto));
        }

        // GET: api/appointments/master/5?categoryId=2
        [HttpGet("master/{masterUserId}")]
        public async Task<ActionResult<IEnumerable<AppointmentListItemDto>>> GetMasterAppointments(
            int masterUserId,
            [FromQuery] int? categoryId,
            [FromQuery] DateTime? date)
        {
            var master = await _context.Users.FindAsync(masterUserId);
            if (master == null)
                return NotFound();

            var resolvedCategoryId = categoryId ?? MasterCategoryHelper.GetCategoryId(master);

            var query = AppointmentsQuery();

            if (resolvedCategoryId.HasValue)
            {
                query = query.Where(a => a.Service!.ServiceGroup!.CategoryId == resolvedCategoryId.Value);
            }
            else
            {
                query = query.Where(a => a.MasterId == masterUserId);
            }

            var filterDate = (date ?? DateTime.Today).Date;
            query = query.Where(a => a.AppointmentDateTime.Date == filterDate);

            var entities = await query
                .OrderBy(a => a.AppointmentDateTime)
                .ToListAsync();

            return Ok(entities.Select(MapToDto));
        }

        // POST: api/appointments
        [HttpPost]
        public async Task<ActionResult<AppointmentListItemDto>> CreateAppointment([FromBody] Appointment appointment)
        {
            appointment.CreatedAt = DateTime.Now;
            appointment.Status = string.IsNullOrWhiteSpace(appointment.Status)
                ? "Pending"
                : appointment.Status;

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            var created = await AppointmentsQuery().FirstAsync(a => a.Id == appointment.Id);
            return CreatedAtAction(nameof(GetAppointments), new { id = appointment.Id }, MapToDto(created));
        }

        // PATCH: api/appointments/5/status
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateAppointmentStatusRequest request)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound();

            appointment.Status = request.Status;
            await _context.SaveChangesAsync();
            return Ok(new { message = "Status updated", status = appointment.Status });
        }

        // PUT: api/appointments/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAppointment(int id, Appointment appointment)
        {
            if (id != appointment.Id)
                return BadRequest();

            _context.Entry(appointment).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Appointments.Any(e => e.Id == id))
                    return NotFound();
                throw;
            }

            return NoContent();
        }

        // DELETE: api/appointments/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAppointment(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound();

            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
