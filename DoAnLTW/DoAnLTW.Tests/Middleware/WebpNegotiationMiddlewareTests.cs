using DoAnLTW.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Moq;

namespace DoAnLTW.Tests.Middleware;

public class WebpNegotiationMiddlewareTests
{
    [Theory]
    [InlineData("/HinhAnh/tui8_1.png", "image/avif, image/webp", true, "/HinhAnh/tui8_1.webp", true)]
    [InlineData("/HinhAnh/tui8_1.png", "image/png", true, "/HinhAnh/tui8_1.png", true)]
    [InlineData("/HinhAnh/tui8_1.png", "image/webp", false, "/HinhAnh/tui8_1.png", true)]
    [InlineData("/images/tui8_1.png", "image/webp", true, "/images/tui8_1.png", false)]
    [InlineData("/HinhAnh/tui8_1.jpg", "image/webp", true, "/HinhAnh/tui8_1.jpg", false)]
    [InlineData("/HinhAnh/../tui8_1.png", "image/webp", true, "/HinhAnh/../tui8_1.png", false)]
    public async Task NegotiatesOnlyEligibleImages(string path, string accept, bool webpExists, string expectedPath, bool expectVary)
    {
        var file = new Mock<IFileInfo>();
        file.SetupGet(f => f.Exists).Returns(webpExists);
        var provider = new Mock<IFileProvider>();
        provider.Setup(p => p.GetFileInfo("HinhAnh/tui8_1.webp")).Returns(file.Object);
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(e => e.WebRootFileProvider).Returns(provider.Object);

        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = path;
        context.Request.Headers.Accept = accept;
        var middleware = new WebpNegotiationMiddleware(_ => Task.CompletedTask, environment.Object);

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedPath, context.Request.Path.Value);
        Assert.Equal(expectVary, context.Response.Headers.Vary.ToString().Contains("Accept"));
    }
}
