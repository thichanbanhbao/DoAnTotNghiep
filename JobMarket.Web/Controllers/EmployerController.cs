using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace JobMarket.Web.Controllers
{
    public class EmployerController : Controller
    {
        // Hiển thị Landing Page giới thiệu dịch vụ cho Employer
        public IActionResult Index()
        {
            return View();
        }
    }
}
