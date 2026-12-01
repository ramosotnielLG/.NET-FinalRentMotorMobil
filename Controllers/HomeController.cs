using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

[Authorize]
public class HomeController : Controller
{
    private readonly MySqlConnection _db;
    public HomeController(MySqlConnection db) => _db = db;

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Customer")) return RedirectToAction("Index", "Portal");

        ViewBag.Vehicles = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM vehicles");
        ViewBag.Available = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM vehicles WHERE status='Tersedia'");
        ViewBag.Running = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM rentals WHERE status='Berjalan'");
        ViewBag.Income = await _db.ExecuteScalarAsync<decimal?>("SELECT SUM(amount) FROM payments") ?? 0m;
        return View();
    }
}