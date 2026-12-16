using System.Reflection;
using DoAnLTW.Data;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DoAnLTW.Tests.Controllers;

public class ControllersDoNotDependOnDbContextTests
{
    [Fact]
    public void NoMvcOrApiController_TakesOrHoldsDbContext()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        var offenders = typeof(Program).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .Where(t => t.GetConstructors(all).Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(DbContext_TuiXach)))
                     || t.GetFields(all | BindingFlags.DeclaredOnly).Any(f => f.FieldType == typeof(DbContext_TuiXach)))
            .Select(t => t.FullName)
            .ToList();
        Assert.Empty(offenders);
    }
}
