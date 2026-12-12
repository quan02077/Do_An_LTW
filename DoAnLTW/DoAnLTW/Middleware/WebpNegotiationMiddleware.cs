using Microsoft.Extensions.FileProviders;

namespace DoAnLTW.Middleware;

public sealed class WebpNegotiationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IFileProvider _files;

    public WebpNegotiationMiddleware(RequestDelegate next, IWebHostEnvironment environment)
    {
        _next = next;
        _files = environment.WebRootFileProvider;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
            && path is not null
            && path.StartsWith("/HinhAnh/", StringComparison.OrdinalIgnoreCase)
            && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
            && !path.Split('/').Contains(".."))
        {
            context.Response.Headers.AppendCommaSeparatedValues("Vary", "Accept");

            if (context.Request.Headers.Accept.ToString().Contains("image/webp", StringComparison.OrdinalIgnoreCase))
            {
                var webpPath = path[..^4] + ".webp";
                if (_files.GetFileInfo(webpPath.TrimStart('/')).Exists)
                    context.Request.Path = webpPath;
            }
        }

        await _next(context);
    }
}
