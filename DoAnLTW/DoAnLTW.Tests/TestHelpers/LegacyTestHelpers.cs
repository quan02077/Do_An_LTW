using System.Security.Claims;
using DoAnLTW.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace DoAnLTW.Tests;

public static class LegacyTestHelpers
{
    public static DbContext_TuiXach CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DbContext_TuiXach>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ReplaceService<IDbContextTransactionManager, FakeInMemoryTransactionManager>()
            .Options;

        return new DbContext_TuiXach(options);
    }

    public static void SetupMockControllerContext(Controller controller)
    {
        var httpContext = new DefaultHttpContext();
        var authServiceMock = new Mock<IAuthenticationService>();

        authServiceMock
            .Setup(x => x.SignInAsync(It.IsAny<HttpContext>(), It.IsAny<string>(), It.IsAny<ClaimsPrincipal>(), It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask);

        var serviceProviderMock = new Mock<IServiceProvider>();
        serviceProviderMock
            .Setup(sp => sp.GetService(typeof(IAuthenticationService)))
            .Returns(authServiceMock.Object);

        var tempDataMock = new Mock<ITempDataDictionaryFactory>();
        serviceProviderMock
            .Setup(sp => sp.GetService(typeof(ITempDataDictionaryFactory)))
            .Returns(tempDataMock.Object);

        httpContext.RequestServices = serviceProviderMock.Object;

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        controller.Url = Mock.Of<IUrlHelper>();
    }
}

public class FakeInMemoryTransactionManager : IDbContextTransactionManager
{
    public IDbContextTransaction CurrentTransaction => null!;
    public IDbContextTransaction BeginTransaction() => new FakeTransaction();
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IDbContextTransaction>(new FakeTransaction());
    public void CommitTransaction() { }
    public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void RollbackTransaction() { }
    public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void ResetState() { }
    public Task ResetStateAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

public class FakeTransaction : IDbContextTransaction
{
    public Guid TransactionId { get; } = Guid.NewGuid();
    public void Commit() { }
    public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Rollback() { }
    public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
