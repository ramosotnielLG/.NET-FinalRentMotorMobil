using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

[Authorize(Roles = "Admin,Staff")]
public class CustomersController : Controller
{
    private readonly MySqlConnection _db;
    public CustomersController(MySqlConnection db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.QueryAsync<Customer>("SELECT * FROM customers ORDER BY id DESC"));

    public IActionResult Create() => View("Form", new Customer());

    [HttpPost]
    public async Task<IActionResult> Create(Customer c)
    {
        try { await _db.ExecuteAsync(@"INSERT INTO customers (name,phone,address,ktp_number)
            VALUES (@Name,@Phone,@Address,@KtpNumber)", c); }
        catch (MySqlException) { ModelState.AddModelError("", "No. KTP sudah terdaftar."); return View("Form", c); }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var c = await _db.QuerySingleOrDefaultAsync<Customer>("SELECT * FROM customers WHERE id=@id", new { id });
        return c == null ? NotFound() : View("Form", c);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Customer c)
    {
        try { await _db.ExecuteAsync(@"UPDATE customers SET name=@Name,phone=@Phone,address=@Address,
            ktp_number=@KtpNumber WHERE id=@Id", c); }
        catch (MySqlException) { ModelState.AddModelError("", "No. KTP sudah dipakai."); return View("Form", c); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        try { await _db.ExecuteAsync("DELETE FROM customers WHERE id=@id", new { id }); }
        catch (MySqlException) { TempData["Error"] = "Pelanggan sudah punya transaksi, tidak bisa dihapus."; }
        return RedirectToAction(nameof(Index));
    }
}