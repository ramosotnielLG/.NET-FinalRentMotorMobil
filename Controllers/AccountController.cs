using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RentalMotorMobil.Models;
using System.Security.Claims;

public class AccountController : Controller
{
    private readonly MySqlConnection _db;
    public AccountController(MySqlConnection db) => _db = db;

    public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        var u = await _db.QuerySingleOrDefaultAsync<User>(
            "SELECT id, username, full_name, role FROM users WHERE username=@username AND password=SHA2(@password,256)",
            new { username, password });
        if (u == null) { ViewBag.Error = "Username/password salah"; return View(); }

        var claims = new List<Claim> {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.FullName), new(ClaimTypes.Role, u.Role) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Login");
    }
}