using BeautySalon.API.Data;
using BeautySalon.API.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautySalon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ServiceGroupsController : Controller
    {
        private readonly ApplicationDbContext _context;
        public ServiceGroupsController(ApplicationDbContext context) => _context = context;

        [HttpGet("byCategory/{categoryId}")]
        public async Task<ActionResult<IEnumerable<ServiceGroup>>> GetGroupsByCategory(int categoryId)
        {
            var groups = await _context.ServiceGroups
                .Include(g => g.Services)
                .Where(g => g.CategoryId == categoryId)
                .ToListAsync();
            return groups;
        }
    }
}
