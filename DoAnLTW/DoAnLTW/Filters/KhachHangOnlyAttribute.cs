using DoAnLTW.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DoAnLTW.Filters;

/// <summary>
/// Giỏ hàng và đơn hàng chỉ dành cho khách. Tài khoản "Người bán" không có hồ sơ KhachHang
/// nên nếu cho chạy tiếp, <c>GetRequiredCustomerIdAsync</c> ném UnauthorizedAccessException và trang báo lỗi 500.
/// Chặn sớm: trang web chuyển về trang chủ kèm thông báo, API trả 403.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class KhachHangOnlyAttribute : ActionFilterAttribute
{
    public const string ThongBao = "Tài khoản quản trị (người bán) không dùng giỏ hàng và đơn hàng. Hãy đăng nhập bằng tài khoản khách hàng để mua sắm.";

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.HttpContext.User.IsInRole(Roles.Admin) && !context.HttpContext.User.IsInRole(Roles.Staff))
        {
            return;
        }

        if (context.Controller.GetType().IsDefined(typeof(ApiControllerAttribute), inherit: true))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Tài khoản quản trị không dùng giỏ hàng.",
                Detail = ThongBao
            })
            { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        if (context.Controller is Controller mvc)
        {
            mvc.TempData["CartError"] = ThongBao;
        }
        context.Result = new RedirectToActionResult("Index", "Home", null);
    }
}
