using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DoAnLTW.Models;
using DoAnLTW.Services;

namespace DoAnLTW.Controllers
{
    public class HomeController : Controller
    {
        private readonly IHomeRender _homeRender;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            IHomeRender homeRender,
            ILogger<HomeController> logger)
        {
            _homeRender = homeRender;
            _logger = logger;
        }

        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var viewModel = await _homeRender.GetAsync(ct);
            return View(viewModel);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult NotFoundPage()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        // trang lỗi tiếng Việt cho 400 (token/phiên hết hạn, dữ liệu sai) và 405 (mở bằng GET một địa chỉ chỉ nhận POST) khi điều hướng bằng trình duyệt.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult StatusPage(int code)
        {
            if (code == StatusCodes.Status404NotFound) return NotFoundPage();
            var status = code is StatusCodes.Status405MethodNotAllowed or StatusCodes.Status429TooManyRequests ? code : StatusCodes.Status400BadRequest;
            Response.StatusCode = status;
            return View("StatusError", status);
        }
    }
}
