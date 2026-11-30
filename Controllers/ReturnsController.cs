using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using RentalMotorMobil.Models;
using System.Security.Claims;

[Authorize]
public class ReturnsController : Controller
{
    private readonly MySqlConnection _db;
    public ReturnsController(MySqlConnection db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.QueryAsync(@"SELECT rt.*, r.rental_code FROM `returns` rt JOIN rentals r ON r.id=rt.rental_id ORDER BY rt.id DESC"));

    public IActionResult Create(int id) => View(new ReturnVm { RentalId = id });

    [HttpPost]
    public async Task<IActionResult> Create(ReturnVm m)
    {
        var rental = await _db.QuerySingleOrDefaultAsync<Rental>(
            "SELECT * FROM rentals WHERE id=@RentalId AND status='Berjalan'", m);
        if (rental == null) return NotFound();

        int lateDays = Math.Max(0, (m.ReturnDate.Date - rental.PlannedReturnDate.Date).Days);
        decimal lateFee = lateDays * rental.DailyRate;      // denda = 1x tarif harian per hari telat
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        await _db.OpenAsync();
        await using var tx = await _db.BeginTransactionAsync();
        await _db.ExecuteAsync(@"INSERT INTO `returns` (rental_id,return_date,late_days,late_fee,notes,user_id)
            VALUES (@RentalId,@ReturnDate,@lateDays,@lateFee,@Notes,@userId)",
            new { m.RentalId, m.ReturnDate, lateDays, lateFee, m.Notes, userId }, tx);
        await _db.ExecuteAsync("UPDATE rentals SET status='Selesai' WHERE id=@RentalId", m, tx);
        await _db.ExecuteAsync("UPDATE vehicles SET status='Tersedia' WHERE id=@VehicleId", rental, tx);
        if (lateFee > 0)
            await _db.ExecuteAsync(@"INSERT INTO payments (rental_id,payment_date,amount,method,payment_type)
                VALUES (@RentalId,NOW(),@lateFee,'Tunai','Denda')", new { m.RentalId, lateFee }, tx);
        await tx.CommitAsync();
        return RedirectToAction("Index", "Rentals");
    }
}