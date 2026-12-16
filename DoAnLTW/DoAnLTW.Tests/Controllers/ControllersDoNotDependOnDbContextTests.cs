using System.Reflection;
using DoAnLTW.Areas.Admin.Controllers;
using DoAnLTW.Data;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class ControllersDoNotDependOnDbContextTests
{
    // Ngoại lệ tạm thời: InventoryController đang được sửa ở nhánh khác (p33), sẽ chuyển sang service ở đợt sau.
    private static readonly HashSet<Type> Exceptions = [typeof(InventoryController)];

    [Fact]
    public void NoMvcController_TakesOrHoldsDbContext()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var offenders = typeof(Program).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(Controller).IsAssignableFrom(t) && !Exceptions.Contains(t))
            .Where(t => t.GetConstructors(all).Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(DbContext_TuiXach)))
                     || t.GetFields(all | BindingFlags.DeclaredOnly).Any(f => f.FieldType == typeof(DbContext_TuiXach)))
            .Select(t => t.FullName)
            .ToList();
        Assert.Empty(offenders);
    }
}
