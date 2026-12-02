using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

[ApiController]
[Route("api/vehicles")]
public class VehiclesApiController : ControllerBase
{
    private readonly MySqlConnection _db;
    public VehiclesApiController(MySqlConnection db) => _db = db;

    // GET /api/vehicles?status=Tersedia  (publik)
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        var sql = "SELECT * FROM vehicles" + (status == null ? "" : " WHERE status=@status") + " ORDER BY id";
        return Ok(await _db.QueryAsync<Vehicle>(sql, new { status }));
    }

    // GET /api/vehicles/3  (publik)
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var v = await _db.QuerySingleOrDefaultAsync<Vehicle>("SELECT * FROM vehicles WHERE id=@id", new { id });
        return v == null ? NotFound() : Ok(v);
    }

    // POST /api/vehicles  (Admin/Staff)
    [HttpPost, Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Create(Vehicle v)
    {
        try
        {
            v.Id = await _db.ExecuteScalarAsync<int>(@"
                INSERT INTO vehicles (type,brand,model,plate_number,year,color,daily_rate,status)
                VALUES (@Type,@Brand,@Model,@PlateNumber,@Year,@Color,@DailyRate,@Status);
                SELECT LAST_INSERT_ID();", v);
        }
        catch (MySqlException) { return Conflict(new { message = "Plat nomor sudah terdaftar." }); }
        return CreatedAtAction(nameof(Get), new { id = v.Id }, v);
    }

    // PUT /api/vehicles/3  (Admin/Staff)
    [HttpPut("{id:int}"), Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Update(int id, Vehicle v)
    {
        v.Id = id;
        var rows = await _db.ExecuteAsync(@"UPDATE vehicles SET type=@Type,brand=@Brand,model=@Model,
            plate_number=@PlateNumber,year=@Year,color=@Color,daily_rate=@DailyRate,status=@Status WHERE id=@Id", v);
        return rows == 0 ? NotFound() : NoContent();
    }

    // DELETE /api/vehicles/3  (Admin/Staff)
    [HttpDelete("{id:int}"), Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var rows = await _db.ExecuteAsync("DELETE FROM vehicles WHERE id=@id", new { id });
            return rows == 0 ? NotFound() : NoContent();
        }
        catch (MySqlException) { return Conflict(new { message = "Kendaraan sudah dipakai transaksi." }); }
    }
}