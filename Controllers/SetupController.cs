using BeautySalon.API.Data;
using BeautySalon.API.Models;
using BeautySalon.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautySalon.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SetupController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;

    public SetupController(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    /// <summary>Создать администратора (логин = ФИО, пароль на ваш выбор).</summary>
    [HttpPost("register-admin")]
    public async Task<IActionResult> RegisterAdmin([FromBody] RegisterAdminRequest request)
    {
        if (!ValidateSetupKey(request.SetupKey))
            return Unauthorized(new { message = "Неверный ключ настройки (Setup:Key)" });

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Укажите логин (ФИО) и пароль" });

        var username = request.Username.Trim();
        if (await _context.Users.AnyAsync(u => u.Username == username))
            return BadRequest(new { message = "Пользователь с таким логином уже существует" });

        var user = new User
        {
            Username = username,
            FullName = string.IsNullOrWhiteSpace(request.FullName) ? username : request.FullName.Trim(),
            PasswordHash = request.Password,
            Phone = request.Phone ?? string.Empty,
            Role = "Admin"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Администратор создан. Войдите в приложении с указанным ФИО и паролем.",
            user.Id,
            user.Username,
            user.FullName,
            user.Role
        });
    }

    /// <summary>Загрузить всех мастеров из мобильного приложения в Users и таблицу Master.</summary>
    [HttpPost("seed-mobile-masters")]
    public async Task<IActionResult> SeedMobileMasters([FromBody] SeedMastersRequest? request)
    {
        if (!ValidateSetupKey(request?.SetupKey))
            return Unauthorized(new { message = "Неверный ключ настройки (Setup:Key)" });

        var password = string.IsNullOrWhiteSpace(request?.DefaultPassword)
            ? MobileMastersCatalog.DefaultMasterPassword
            : request!.DefaultPassword!;

        var createdUsers = 0;
        var updatedUsers = 0;
        var createdSalonMasters = 0;

        foreach (var seed in MobileMastersCatalog.All)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == seed.Username);
            if (user == null)
            {
                user = new User
                {
                    Username = seed.Username,
                    FullName = seed.FullName,
                    Phone = seed.Phone,
                    PasswordHash = password,
                    Role = "Master"
                };
                _context.Users.Add(user);
                createdUsers++;
            }
            else
            {
                user.FullName = seed.FullName;
                user.Phone = seed.Phone;
                user.Role = "Master";
                if (!string.IsNullOrWhiteSpace(password))
                    user.PasswordHash = password;
                updatedUsers++;
            }

            var salonMaster = await _context.SalonMasters.FirstOrDefaultAsync(m => m.Name == seed.FullName);
            if (salonMaster == null)
            {
                _context.SalonMasters.Add(new SalonMaster
                {
                    Name = seed.FullName,
                    Phone = seed.Phone,
                    Post = seed.Post,
                    Address = "Салон AV BEAUTY",
                    Email = seed.Email
                });
                createdSalonMasters++;
            }
            else
            {
                salonMaster.Phone = seed.Phone;
                salonMaster.Post = seed.Post;
                salonMaster.Email = seed.Email;
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Мастера из мобильного приложения загружены.",
            createdUsers,
            updatedUsers,
            createdSalonMasters,
            totalInCatalog = MobileMastersCatalog.All.Count,
            defaultPassword = password,
            masters = MobileMastersCatalog.All.Select(m => new { m.Username, m.FullName, loginHint = $"Логин: {m.FullName} или {m.Username}" })
        });
    }

    private bool ValidateSetupKey(string? key)
    {
        var expected = _configuration["Setup:Key"];
        if (string.IsNullOrWhiteSpace(expected))
            return true;
        return string.Equals(expected, key, StringComparison.Ordinal);
    }
}

public class RegisterAdminRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? SetupKey { get; set; }
}

public class SeedMastersRequest
{
    public string? SetupKey { get; set; }
    public string? DefaultPassword { get; set; }
}
