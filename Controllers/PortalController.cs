using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using System.Security.Claims;

[Authorize(Roles = "Customer")]
public class PortalController : Controller
{
    private readonly MySqlConnection _db;
    public PortalController(MySqlConnection db) => _db = db;
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IActionResult> Index() =>
        View(await _db.QueryAsync<Vehicle>("SELECT * FROM vehicles WHERE status='Tersedia' ORDER BY type, brand"));

    private Task<Vehicle?> GetVehicle(int id) => _db.QuerySingleOrDefaultAsync<Vehicle>(
        "SELECT * FROM vehicles WHERE id=@id AND status='Tersedia'", new { id });

    public async Task<IActionResult> Rent(int id)
    {
        var v = await GetVehicle(id);
        if (v == null) return NotFound();
        ViewBag.Vehicle = v;
        return View(new Rental { VehicleId = id, RentalDate = DateTime.Today, PlannedReturnDate = DateTime.Today.AddDays(1) });
    }

    [HttpPost]
    public async Task<IActionResult> Rent(Rental r)
    {
        var v = await GetVehicle(r.VehicleId);
        if (v == null) return NotFound();
        ViewBag.Vehicle = v;

        r.TotalDays = (r.PlannedReturnDate.Date - r.RentalDate.Date).Days;
        if (r.RentalDate.Date < DateTime.Today || r.TotalDays < 1)
        { ModelState.AddModelError("", "Tanggal tidak valid (minimal 1 hari, mulai hari ini)."); return View(r); }

        var customerId = await _db.ExecuteScalarAsync<int?>("SELECT id FROM customers WHERE user_id=@UserId", new { UserId });
        if (customerId == null) return Forbid();

        r.DailyRate = v.DailyRate; r.TotalCost = v.DailyRate * r.TotalDays;
        var count = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM rentals") + 1;
        r.RentalCode = $"RNT-{r.RentalDate:yyyyMMdd}-{count:000}";

        await _db.OpenAsync();
        await using var tx = await _db.BeginTransactionAsync();
        // klaim kendaraan: hanya berhasil bila masih Tersedia
        var claimed = await _db.ExecuteAsync(
            "UPDATE vehicles SET status='Disewa' WHERE id=@VehicleId AND status='Tersedia'", new { r.VehicleId }, tx);
        if (claimed == 0)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError("", "Kendaraan baru saja disewa orang lain.");
            return View(r);
        }
        var rentalId = await _db.ExecuteScalarAsync<int>(@"
            INSERT INTO rentals (rental_code,customer_id,vehicle_id,user_id,rental_date,planned_return_date,total_days,daily_rate,total_cost)
            VALUES (@RentalCode,@customerId,@VehicleId,@UserId,@RentalDate,@PlannedReturnDate,@TotalDays,@DailyRate,@TotalCost);
            SELECT LAST_INSERT_ID();",
            new
            {
                r.RentalCode,
                customerId,
                r.VehicleId,
                UserId,
                r.RentalDate,
                r.PlannedReturnDate,
                r.TotalDays,
                r.DailyRate,
                r.TotalCost
            }, tx);
        await _db.ExecuteAsync(@"INSERT INTO payments (rental_id,payment_date,amount,method,payment_type)
            VALUES (@rentalId,NOW(),@TotalCost,@Method,'Sewa')",
            new { rentalId, r.TotalCost, Method = r.Method ?? "Transfer" }, tx);
        await tx.CommitAsync();
        return RedirectToAction(nameof(MyRentals));
    }

    public async Task<IActionResult> MyRentals() =>
        View(await _db.QueryAsync<Rental>(@"
            SELECT r.*, CONCAT(v.brand,' ',v.model,' (',v.plate_number,')') AS VehicleName
            FROM rentals r JOIN customers c ON c.id=r.customer_id JOIN vehicles v ON v.id=r.vehicle_id
            WHERE c.user_id=@UserId ORDER BY r.id DESC", new { UserId }));
}