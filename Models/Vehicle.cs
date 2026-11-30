namespace RentalMotorMobil.Models
{
    public class Vehicle
    {
        public int Id { get; set; }
        public string Type { get; set; } = "Motor";
        public string Brand { get; set; } = ""; public string Model { get; set; } = "";
        public string PlateNumber { get; set; } = ""; public int Year { get; set; }
        public string Color { get; set; } = ""; public decimal DailyRate { get; set; }
        public string Status { get; set; } = "Tersedia";
    }
}
