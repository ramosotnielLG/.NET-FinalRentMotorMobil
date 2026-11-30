using Microsoft.AspNetCore.Mvc;

namespace RentalMotorMobil.Controllers
{
    public class VehiclesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
