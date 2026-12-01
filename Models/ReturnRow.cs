namespace RentalMotorMobil.Models;

public class ReturnRow
{
    public int Id { get; set; }
    public string RentalCode { get; set; } = "";
    public DateTime ReturnDate { get; set; }
    public int LateDays { get; set; }
    public decimal LateFee { get; set; }
    public string? Notes { get; set; }
}