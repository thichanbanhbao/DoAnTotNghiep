using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace JobMarket.Web.Controllers
{
    public class EmployerController : Controller
    {
        // Nếu HR đã đăng nhập thì vào thẳng Bảng điều khiển tuyển dụng; khách chưa đăng nhập mới xem trang giới thiệu
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Employer"))
            {
                return RedirectToAction("Posted", "Job");
            }
            return View();
        }
    }
}
