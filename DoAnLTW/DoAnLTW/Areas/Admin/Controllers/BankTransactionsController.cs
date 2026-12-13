using System.Text.Json;
using DoAnLTW.Constants;
using DoAnLTW.Data;
using DoAnLTW.Models;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Areas.Admin.Controllers;

[Authorize(Roles = Roles.Admin)]
public class BankTransactionsController(
    IBankWebhookService webhookService,
    DbContext_TuiXach db,
    IWebHostEnvironment env,
    IConfiguration configuration,
    TimeProvider? timeProvider = null) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? status, CancellationToken ct)
    {
        var list = await webhookService.GetRecentTransactionsAsync(status, 100, ct);
        ViewBag.SelectedStatus = status ?? "all";
        ViewBag.IsDevelopment = env.IsDevelopment();
        ViewBag.HasWebhookSecret = !string.IsNullOrWhiteSpace(configuration[BankWebhookService.SecretConfigKey]);

        if (env.IsDevelopment())
        {
            ViewBag.PendingOrders = await db.DonHangs.AsNoTracking()
                .Where(d => d.phuongThucThanhToan == PaymentMethod.ChuyenKhoan &&
                            d.trangThai == OrderStatus.ChoDuyet &&
                            d.trangThaiThanhToan != PaymentStatus.DaThanhToan)
                .OrderByDescending(d => d.maDH)
                .Take(20)
                .Select(d => new { d.maDH, d.tongTien, d.tenNguoiNhan })
                .ToListAsync(ct);
        }

        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id, CancellationToken ct)
    {
        var ok = await webhookService.MarkResolvedAsync(id, ct);
        TempData[ok ? "BankSuccess" : "BankError"] = ok
            ? "Đã đánh dấu đã xử lý thủ công cho giao dịch."
            : "Không tìm thấy giao dịch cần cập nhật.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateDev(string transactionId, decimal amount, string description, CancellationToken ct)
    {
        if (!env.IsDevelopment()) return NotFound();

        var secret = configuration[BankWebhookService.SecretConfigKey]?.Trim();
        if (string.IsNullOrWhiteSpace(secret))
        {
            TempData["BankError"] = "Chưa cấu hình Payments:WebhookSecret trong biến môi trường hoặc user-secrets.";
            return RedirectToAction(nameof(Index));
        }

        var txId = string.IsNullOrWhiteSpace(transactionId) ? $"DEMO-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}" : transactionId.Trim();
        var rawBody = JsonSerializer.Serialize(new
        {
            transactionId = txId,
            amount,
            description = (description ?? string.Empty).Trim(),
            occurredAt = (timeProvider ?? TimeProvider.System).GetUtcNow()
        });
        var ts = (timeProvider ?? TimeProvider.System).GetUtcNow().ToUnixTimeSeconds();
        var sig = BankWebhookService.ComputeSignature(secret, ts, rawBody);

        var res = await webhookService.ProcessSignedAsync(rawBody, ts.ToString(), sig, ct);
        TempData[res.StatusCode == 200 ? "BankSuccess" : "BankError"] = $"[{res.StatusCode} / {res.Outcome}] {res.Message}";
        return RedirectToAction(nameof(Index));
    }
}
