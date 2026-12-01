using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MySqlConnector;
using System.Security.Claims;

[Authorize(Roles = "Admin,Staff")]
public class RentalsController : Controller
{
    private readonly MySqlConnection _db;
    public RentalsController(MySqlConnection db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.QueryAsync<Rental>(@"
            SELECT r.*, c.name AS CustomerName, CONCAT(v.brand,' ',v.model,' (',v.plate_number,')') AS VehicleName
            FROM rentals r JOIN customers c ON c.id=r.customer_id JOIN vehicles v ON v.id=r.vehicle_id
            ORDER BY r.id DESC"));

    private async Task LoadDropdowns()
    {
        ViewBag.Customers = new SelectList(await _db.QueryAsync<Customer>("SELECT id, name FROM customers"), "Id", "Name");
        ViewBag.Vehicles = (await _db.QueryAsync<Vehicle>("SELECT * FROM vehicles WHERE status='Tersedia'"))
            .Select(v => new SelectListItem($"{v.Brand} {v.Model} - {v.PlateNumber} (Rp {v.DailyRate:N0}/hari)", v.Id.ToString()));
    }

    public async Task<IActionResult> Create()
    {
        await LoadDropdowns();
        return View(new Rental { RentalDate = DateTime.Today, PlannedReturnDate = DateTime.Today.AddDays(1) });
    }

    [HttpPost]
    public async Task<IActionResult> Create(Rental r)
    {
        r.TotalDays = (r.PlannedReturnDate.Date - r.RentalDate.Date).Days;
        if (r.TotalDays < 1) { ModelState.AddModelError("", "Tanggal kembali minimal 1 hari setelah sewa"); await LoadDropdowns(); return View(r); }

        var rate = await _db.ExecuteScalarAsync<decimal?>(
            "SELECT daily_rate FROM vehicles WHERE id=@VehicleId AND status='Tersedia'", new { r.VehicleId }) ?? 0m;
        if (rate == 0) { ModelState.AddModelError("", "Kendaraan tidak tersedia"); await LoadDropdowns(); return View(r); }

        r.DailyRate = rate; r.TotalCost = rate * r.TotalDays;
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var count = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM rentals") + 1;
        r.RentalCode = $"RNT-{r.RentalDate:yyyyMMdd}-{count:000}";

        await _db.OpenAsync();
        await using var tx = await _db.BeginTransactionAsync();
        var rentalId = await _db.ExecuteScalarAsync<int>(@"
            INSERT INTO rentals (rental_code,customer_id,vehicle_id,user_id,rental_date,planned_return_date,total_days,daily_rate,total_cost)
            VALUES (@RentalCode,@CustomerId,@VehicleId,@uid,@RentalDate,@PlannedReturnDate,@TotalDays,@DailyRate,@TotalCost);
            SELECT LAST_INSERT_ID();",
            new
            {
                r.RentalCode,
                r.CustomerId,
                r.VehicleId,
                uid = userId,
                r.RentalDate,
                r.PlannedReturnDate,
                r.TotalDays,
                r.DailyRate,
                r.TotalCost
            }, tx);
        await _db.ExecuteAsync("UPDATE vehicles SET status='Disewa' WHERE id=@VehicleId", new { r.VehicleId }, tx);
        await _db.ExecuteAsync(@"INSERT INTO payments (rental_id,payment_date,amount,method,payment_type)
            VALUES (@rentalId,NOW(),@TotalCost,@Method,'Sewa')",
            new { rentalId, r.TotalCost, Method = r.Method ?? "Tunai" }, tx);
        await tx.CommitAsync();
        return RedirectToAction(nameof(Index));
    }
}