using BeautySalon.API.Data;
using BeautySalon.API.Models;
using BeautySalon.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace BeautySalon.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private static readonly ConcurrentDictionary<string, SmsCodeEntry> SmsCodes = new();
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // POST: api/auth/login
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            // Ищем пользователя с таким логином
            var login = request.Username.Trim();
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == login || u.FullName == login);

            // Проверяем пароль (пока просто сравнением строк, позже добавим хэширование)
            if (user == null || user.PasswordHash != request.Password)
                return Unauthorized(new { message = "Invalid username or password" });

            // Возвращаем данные пользователя (позже здесь будет JWT токен)
            return Ok(new
            {
                user.Id,
                user.Username,
                user.FullName,
                user.Role,
                user.Phone,
                CategoryId = MasterCategoryHelper.GetCategoryId(user)
            });
        }

        // POST: api/auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            // Проверяем, не занят ли логин
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return BadRequest(new { message = "Username already exists" });

            var user = new User
            {
                Username = request.Username,
                PasswordHash = request.Password, // Временно, потом нужно хэшировать!
                FullName = request.FullName,
                Phone = request.Phone,
                Role = "Client" // По умолчанию - клиент
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User registered successfully" });
        }

        // POST: api/auth/send-code
        [HttpPost("send-code")]
        public async Task<IActionResult> SendCode([FromBody] SendCodeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Phone))
                return BadRequest(new { message = "Phone is required" });

            var phone = NormalizePhone(request.Phone);
            if (string.IsNullOrWhiteSpace(phone))
                return BadRequest(new { message = "Invalid phone" });

            var code = Random.Shared.Next(100000, 999999).ToString();
            SmsCodes[phone] = new SmsCodeEntry
            {
                Code = code,
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10)
            };

            var apiId = _configuration["SmsRu:ApiId"];
            if (string.IsNullOrWhiteSpace(apiId))
                return StatusCode(500, new { message = "SmsRu ApiId is not configured" });

            var sent = await SendSmsViaSmsRuAsync(apiId, phone, code);
            if (!sent)
                return StatusCode(502, new { message = "Failed to send SMS via provider" });

            return Ok(new { message = "Code sent" });
        }

        // POST: api/auth/verify-code
        [HttpPost("verify-code")]
        public IActionResult VerifyCode([FromBody] VerifyCodeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Phone) || string.IsNullOrWhiteSpace(request.Code))
                return BadRequest(new { message = "Phone and code are required" });

            var phone = NormalizePhone(request.Phone);
            if (!SmsCodes.TryGetValue(phone, out var entry))
                return BadRequest(new { message = "Code not found" });

            if (entry.ExpiresAtUtc < DateTime.UtcNow)
            {
                SmsCodes.TryRemove(phone, out _);
                return BadRequest(new { message = "Code expired" });
            }

            if (!string.Equals(entry.Code, request.Code.Trim(), StringComparison.Ordinal))
                return BadRequest(new { message = "Invalid code" });

            SmsCodes.TryRemove(phone, out _);
            return Ok(new { message = "Code verified" });
        }

        private static string NormalizePhone(string phone)
        {
            return new string(phone.Where(char.IsDigit).ToArray());
        }
           

        private static async Task<bool> SendSmsViaSmsRuAsync(string apiId, string phone, string code)
        {
            using var http = new HttpClient();

            phone = new string(phone.Where(char.IsDigit).ToArray());

            var text = Uri.EscapeDataString($"BeautySalon code: {code}");

            var url =
                $"https://sms.ru/sms/send?api_id={Uri.EscapeDataString(apiId)}" +
                $"&to={phone}" +
                $"&msg={text}" +
                $"&json=1&test=1";

            var response = await http.GetAsync(url);

            var body = await response.Content.ReadAsStringAsync();

            return body.Contains("\"status_code\":100");
         

        }
    }


    // Классы для данных запроса
    public class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class RegisterRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
    }

    public class SendCodeRequest
    {
        public string Phone { get; set; }
    }

    public class VerifyCodeRequest
    {
        public string Phone { get; set; }
        public string Code { get; set; }
    }

    public class SmsCodeEntry
    {
        public string Code { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
    }
}
