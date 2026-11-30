using Microsoft.AspNetCore.Mvc;

namespace RentalMotorMobil.Controllers
{
    public class RentalsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
