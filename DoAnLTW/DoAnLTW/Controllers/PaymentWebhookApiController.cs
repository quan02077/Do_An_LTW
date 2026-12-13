using System.Text;
using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentWebhookApiController(IBankWebhookService webhookService) : ControllerBase
{
    private const int MaxBodyBytes = 64 * 1024;

    [HttpPost("webhook")]
    [RequestSizeLimit(MaxBodyBytes)]
    public async Task<IActionResult> ReceiveWebhook(CancellationToken ct)
    {
        if (Request.ContentLength is > MaxBodyBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new { outcome = "payload_too_large", message = "Payload vượt quá giới hạn 64KB." });

        using var reader = new StreamReader(Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 4096, leaveOpen: true);
        var rawBody = await reader.ReadToEndAsync(ct);
        if (Encoding.UTF8.GetByteCount(rawBody) > MaxBodyBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new { outcome = "payload_too_large", message = "Payload vượt quá giới hạn 64KB." });

        var timestamp = Request.Headers["X-Webhook-Timestamp"].FirstOrDefault();
        var signature = Request.Headers["X-Webhook-Signature"].FirstOrDefault();

        var result = await webhookService.ProcessSignedAsync(rawBody, timestamp, signature, ct);
        return StatusCode(result.StatusCode, new
        {
            outcome = result.Outcome,
            message = result.Message,
            matchedOrderId = result.MatchedOrderId
        });
    }
}
