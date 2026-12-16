using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[Authorize]
public sealed class OrderQrController(IOrderLookupService orders, ICurrentCustomerService currentCustomer) : Controller
{
    [HttpGet("/Orders/OrderQr/{id:int}")]
    public async Task<IActionResult> Index(int id, CancellationToken ct)
    {
        var backOffice = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Staff);
        if (!backOffice)
        {
            if (!User.IsInRole(Roles.Customer)) return NotFound();
            var customerId = await currentCustomer.GetRequiredCustomerIdAsync(ct);
            if (!await orders.ExistsForCustomerAsync(id, customerId, ct)) return NotFound();
        }
        else if (!await orders.ExistsAsync(id, ct)) return NotFound();

        var url = Url.Action("Index", "Warranty", new { maDon = $"DH{id:D2}" }, Request.Scheme);
        if (url is null) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        return File(VietQrService.RenderPng(url), "image/png");
    }
}
