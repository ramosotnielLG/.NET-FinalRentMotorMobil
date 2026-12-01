using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using System.Security.Claims;

public class AccountController : Controller
{
    private readonly MySqlConnection _db;
    public AccountController(MySqlConnection db) => _db = db;
    public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        var u = await _db.QuerySingleOrDefaultAsync<AppUser>(
            "SELECT id, username, full_name, role FROM users WHERE username=@username AND password=SHA2(@password,256)",
            new { username, password });
        if (u == null) { ViewBag.Error = "Username/password salah"; return View(); }
        var claims = new List<Claim> {
            new(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new(ClaimTypes.Name, u.FullName), new(ClaimTypes.Role, u.Role) };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        return RedirectToAction("Index", u.Role == "Customer" ? "Portal" : "Home");
    }

    public IActionResult AccessDenied() => Content("Akses ditolak.");

    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(string username, string password, string fullName,
        string phone, string address, string ktp)
    {
        if (ktp?.Length != 16 || !ktp.All(char.IsDigit))
        { ViewBag.Error = "No. KTP harus 16 digit angka."; return View(); }

        await _db.OpenAsync();
        await using var tx = await _db.BeginTransactionAsync();
        try
        {
            var uid = await _db.ExecuteScalarAsync<int>(@"
            INSERT INTO users (username,password,full_name,role)
            VALUES (@username,SHA2(@password,256),@fullName,'Customer');
            SELECT LAST_INSERT_ID();", new { username, password, fullName }, tx);
            await _db.ExecuteAsync(@"INSERT INTO customers (name,phone,address,ktp_number,user_id)
            VALUES (@fullName,@phone,@address,@ktp,@uid)", new { fullName, phone, address, ktp, uid }, tx);
            await tx.CommitAsync();
        }
        catch (MySqlException)
        {
            await tx.RollbackAsync();
            ViewBag.Error = "Username atau No. KTP sudah terdaftar.";
            return View();
        }
        return RedirectToAction(nameof(Login));
    }

    public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync(); return RedirectToAction("Login"); }
}