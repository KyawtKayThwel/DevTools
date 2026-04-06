using Microsoft.AspNetCore.Mvc;

namespace DevUtilsApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult JsonFormatter()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}
