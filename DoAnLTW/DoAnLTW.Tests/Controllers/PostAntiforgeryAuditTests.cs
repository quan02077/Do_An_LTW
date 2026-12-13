using DoAnLTW.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests;

public class PostAntiforgeryAuditTests
{
    [Fact]
    public void MvcFormPostsRequireAntiforgeryToken()
    {
        var assembly = typeof(AccountController).Assembly;
        var exceptions = new[] { typeof(PaymentWebhookApiController) };
        var posts = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t) && !exceptions.Contains(t))
            .SelectMany(t => t.GetMethods().Where(m => m.GetCustomAttributes(typeof(HttpPostAttribute), true).Length > 0));
        Assert.All(posts, method => Assert.NotEmpty(method.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), true)));
    }
}
