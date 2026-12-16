using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Controllers;

[Authorize]
public sealed class OrderQrController(DbContext_TuiXach db, ICurrentCustomerService currentCustomer) : Controller
{
    [HttpGet("/Orders/OrderQr/{id:int}")]
    public async Task<IActionResult> Index(int id, CancellationToken ct)
    {
        var backOffice = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Staff);
        if (!backOffice)
        {
            if (!User.IsInRole(Roles.Customer)) return NotFound();
            var customerId = await currentCustomer.GetRequiredCustomerIdAsync(ct);
            if (!await db.DonHangs.AnyAsync(x => x.maDH == id && x.maKH == customerId, ct)) return NotFound();
        }
        else if (!await db.DonHangs.AnyAsync(x => x.maDH == id, ct)) return NotFound();

        var url = Url.Action("Index", "Warranty", new { maDon = $"DH{id:D2}" }, Request.Scheme);
        if (url is null) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        return File(VietQrService.RenderPng(url), "image/png");
    }
}
