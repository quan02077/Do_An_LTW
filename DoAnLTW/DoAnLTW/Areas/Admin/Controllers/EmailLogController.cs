using DoAnLTW.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnLTW.Areas.Admin.Controllers;

public class EmailLogController(IEmailVerificationService service) : AdminBaseController
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await service.GetLogsAsync(200, ct));
}
