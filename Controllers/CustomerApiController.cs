using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

[ApiController]
[Route("api/customers")]
[Authorize(Roles = "Admin,Staff")]
public class CustomersApiController : ControllerBase
{
    private readonly MySqlConnection _db;
    public CustomersApiController(MySqlConnection db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.QueryAsync<Customer>("SELECT * FROM customers ORDER BY id"));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var c = await _db.QuerySingleOrDefaultAsync<Customer>("SELECT * FROM customers WHERE id=@id", new { id });
        return c == null ? NotFound() : Ok(c);
    }
}