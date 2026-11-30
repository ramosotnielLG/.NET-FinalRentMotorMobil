namespace RentalMotorMobil.Models
{
    public class ReturnVm
    {
        public int RentalId { get; set; }
        public DateTime ReturnDate { get; set; } = DateTime.Today; public string? Notes { get; set; }
    }
}
