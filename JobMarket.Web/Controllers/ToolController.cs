using Microsoft.AspNetCore.Mvc;

namespace JobMarket.Web.Controllers
{
    public class ToolController : Controller
    {
        public IActionResult Quiz()
        {
            ViewData["Title"] = "Trắc nghiệm nghề nghiệp";
            return View();
        }

        public IActionResult Salary()
        {
            ViewData["Title"] = "Tính lương Gross - Net";
            return View();
        }

        public IActionResult Tax()
        {
            ViewData["Title"] = "Tính thuế TNCN";
            return View();
        }
    }
}
