using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using System.Security.Claims;

[ApiController]
[Route("api/auth")]
[Route("api/vehicles")]
public class AuthApiController : ControllerBase
{
    private readonly MySqlConnection _db;
    public AuthApiController(MySqlConnection db) => _db = db;

    public record LoginDto(string Username, string Password);

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var u = await _db.QuerySingleOrDefaultAsync<AppUser>(
            "SELECT id, username, full_name, role FROM users WHERE username=@Username AND password=SHA2(@Password,256)", dto);
        if (u == null) return Unauthorized(new { message = "Username/password salah" });

        var claims = new List<Claim> {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.FullName), new(ClaimTypes.Role, u.Role) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        return Ok(new { u.Username, u.FullName, u.Role });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}