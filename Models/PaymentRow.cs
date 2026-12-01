namespace RentalMotorMobil.Models;

public class PaymentRow
{
    public int Id { get; set; }
    public string RentalCode { get; set; } = "";
    public string CustomerName { get; set; } = ""; 
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "";
    public string PaymentType { get; set; } = "";
}