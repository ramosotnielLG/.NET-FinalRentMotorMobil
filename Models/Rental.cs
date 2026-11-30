namespace RentalMotorMobil.Models
{
    public class Rental
    {
        public int Id { get; set; }
        public string RentalCode { get; set; } = "";
        public int CustomerId { get; set; }
        public int VehicleId { get; set; }
        public DateTime RentalDate { get; set; }
        public DateTime PlannedReturnDate { get; set; }
        public int TotalDays { get; set; }
        public decimal DailyRate { get; set; }
        public decimal TotalCost { get; set; }
        public string Status { get; set; } = "";
        public string? CustomerName { get; set; }   // hasil JOIN
        public string? VehicleName { get; set; }    // hasil JOIN
        public string? Method { get; set; }         // dipakai saat form
    }
}
