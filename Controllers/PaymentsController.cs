using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

[Authorize]
public class PaymentsController : Controller
{
    private readonly MySqlConnection _db;
    public PaymentsController(MySqlConnection db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var data = await _db.QueryAsync(@"
            SELECT p.id, r.rental_code AS RentalCode, c.name AS CustomerName,
                   p.payment_date AS PaymentDate, p.amount AS Amount,
                   p.method AS Method, p.payment_type AS PaymentType
            FROM payments p
            JOIN rentals r   ON r.id = p.rental_id
            JOIN customers c ON c.id = r.customer_id
            ORDER BY p.id DESC");

        ViewBag.Total = await _db.ExecuteScalarAsync<decimal?>("SELECT SUM(amount) FROM payments") ?? 0m;
        return View(data);
    }
}