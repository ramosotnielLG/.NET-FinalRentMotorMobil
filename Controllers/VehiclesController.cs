using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RentalMotorMobil.Models;

[Authorize]
public class VehiclesController : Controller
{
	private readonly MySqlConnection _db;
	public VehiclesController(MySqlConnection db) => _db = db;

	public async Task<IActionResult> Index() =>
		View(await _db.QueryAsync<Vehicle>("SELECT * FROM vehicles ORDER BY id DESC"));

	public IActionResult Create() => View(new Vehicle());

	[HttpPost]
	public async Task<IActionResult> Create(Vehicle v)
	{
		await _db.ExecuteAsync(@"INSERT INTO vehicles (type,brand,model,plate_number,year,color,daily_rate,status)
            VALUES (@Type,@Brand,@Model,@PlateNumber,@Year,@Color,@DailyRate,@Status)", v);
		return RedirectToAction(nameof(Index));
	}

	public async Task<IActionResult> Edit(int id)
	{
		var v = await _db.QuerySingleOrDefaultAsync<Vehicle>("SELECT * FROM vehicles WHERE id=@id", new { id });
		return v == null ? NotFound() : View(v);
	}

	[HttpPost]
	public async Task<IActionResult> Edit(Vehicle v)
	{
		await _db.ExecuteAsync(@"UPDATE vehicles SET type=@Type,brand=@Brand,model=@Model,plate_number=@PlateNumber,
            year=@Year,color=@Color,daily_rate=@DailyRate,status=@Status WHERE id=@Id", v);
		return RedirectToAction(nameof(Index));
	}

	[HttpPost]
	public async Task<IActionResult> Delete(int id)
	{
		try { await _db.ExecuteAsync("DELETE FROM vehicles WHERE id=@id", new { id }); }
		catch (MySqlException) { TempData["Error"] = "Kendaraan sudah dipakai transaksi, tidak bisa dihapus."; }
		return RedirectToAction(nameof(Index));
	}
}