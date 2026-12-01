using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using System.Security.Claims;

[Authorize(Roles = "Admin,Staff")]
public class ReturnsController : Controller
{
    private readonly MySqlConnection _db;
    public ReturnsController(MySqlConnection db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.QueryAsync<ReturnRow>(@"
            SELECT rt.id, r.rental_code AS RentalCode, rt.return_date AS ReturnDate,
                   rt.late_days AS LateDays, rt.late_fee AS LateFee, rt.notes AS Notes
            FROM `returns` rt JOIN rentals r ON r.id = rt.rental_id ORDER BY rt.id DESC"));

    public IActionResult Create(int id) => View(new ReturnVm { RentalId = id });

    [HttpPost]
    public async Task<IActionResult> Create(ReturnVm m)
    {
        var rental = await _db.QuerySingleOrDefaultAsync<Rental>(
            "SELECT * FROM rentals WHERE id=@RentalId AND status='Berjalan'", new { m.RentalId });
        if (rental == null) return NotFound();

        int lateDays = Math.Max(0, (m.ReturnDate.Date - rental.PlannedReturnDate.Date).Days);
        decimal lateFee = lateDays * rental.DailyRate;
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        await _db.OpenAsync();
        await using var tx = await _db.BeginTransactionAsync();
        await _db.ExecuteAsync(@"INSERT INTO `returns` (rental_id,return_date,late_days,late_fee,notes,user_id)
            VALUES (@RentalId,@ReturnDate,@lateDays,@lateFee,@Notes,@userId)",
            new { m.RentalId, m.ReturnDate, lateDays, lateFee, m.Notes, userId }, tx);
        await _db.ExecuteAsync("UPDATE rentals SET status='Selesai' WHERE id=@RentalId", new { m.RentalId }, tx);
        await _db.ExecuteAsync("UPDATE vehicles SET status='Tersedia' WHERE id=@VehicleId", new { rental.VehicleId }, tx);
        if (lateFee > 0)
            await _db.ExecuteAsync(@"INSERT INTO payments (rental_id,payment_date,amount,method,payment_type)
                VALUES (@RentalId,NOW(),@lateFee,'Tunai','Denda')", new { m.RentalId, lateFee }, tx);
        await tx.CommitAsync();
        return RedirectToAction("Index", "Rentals");
    }
}