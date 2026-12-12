using System.Reflection;
using DoAnLTW.Services;
using DoAnLTW.Tests.TestHelpers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DoAnLTW.Tests.Services;

public class ConcurrencyGuardTests
{
    // SqlException không có constructor công khai: tạo qua reflection như các thư viện test vẫn làm.
    internal static SqlException MakeSqlException(int number)
    {
        var errorCtor = typeof(SqlError).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .OrderByDescending(c => c.GetParameters().Length).First();
        var args = errorCtor.GetParameters().Select(p => p.ParameterType switch
        {
            var t when t == typeof(int) => (object)number,
            var t when t == typeof(byte) => (byte)0,
            var t when t == typeof(string) => "test",
            var t when t == typeof(uint) => 0u,
            var t when t == typeof(Exception) => null!,
            var t when t == typeof(bool) => false,
            var t => t.IsValueType ? Activator.CreateInstance(t)! : null!
        }).ToArray();
        var error = (SqlError)errorCtor.Invoke(args);
        var collection = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), true)!;
        typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(collection, [error]);
        return (SqlException)typeof(SqlException)
            .GetMethod("CreateException", BindingFlags.Static | BindingFlags.NonPublic, [typeof(SqlErrorCollection), typeof(string)])!
            .Invoke(null, [collection, "11.0.0"])!;
    }

    [Theory]
    [InlineData(1205, true)]
    [InlineData(1222, true)]
    [InlineData(3960, true)]
    [InlineData(2627, false)]
    [InlineData(547, false)]
    public void IsTransient_RecognizesLockAndSnapshotErrors(int number, bool expected)
    {
        var wrapped = new DbUpdateException("lỗi", MakeSqlException(number));
        Assert.Equal(expected, ConcurrencyGuard.IsTransient(wrapped));
    }

    [Fact]
    public void IsTransient_TreatsConcurrencyExceptionAsTransient() =>
        Assert.True(ConcurrencyGuard.IsTransient(new DbUpdateConcurrencyException("x")));

    [Theory]
    [InlineData(2601)]
    [InlineData(2627)]
    public void IsDuplicateKey_RecognizesUniqueViolations(int number) =>
        Assert.True(ConcurrencyGuard.IsDuplicateKey(new DbUpdateException("x", MakeSqlException(number))));

    [Fact]
    public async Task Retry_SucceedsAfterTwoDeadlocks_AndClearsTracker()
    {
        await using var db = TestDbContextFactory.Create();
        var calls = 0;
        var delays = new List<int>();
        var result = await ConcurrencyGuard.RunSerializableAsync(db, () =>
        {
            calls++;
            if (calls < 3) throw new DbUpdateException("deadlock", MakeSqlException(1205));
            return Task.FromResult(42);
        }, "busy", a => { delays.Add(a); return Task.CompletedTask; });

        Assert.Equal(42, result);
        Assert.Equal(3, calls);
        Assert.Equal([1, 2], delays);
    }

    [Fact]
    public async Task Retry_GivesUpAfterThreeAttempts_WithFriendlyInvalidOperation()
    {
        await using var db = TestDbContextFactory.Create();
        var calls = 0;
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ConcurrencyGuard.RunSerializableAsync<int>(db, () =>
            {
                calls++;
                throw new DbUpdateException("deadlock", MakeSqlException(1205));
            }, "Hệ thống đang bận", _ => Task.CompletedTask));

        Assert.Equal(3, calls);
        Assert.Equal("Hệ thống đang bận", ex.Message);
        Assert.IsType<DbUpdateException>(ex.InnerException);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(-3, true)]
    [InlineData(-2, false)]
    [InlineData(-999, false)]
    public void IsTransient_ClassifiesAppLockReturnCodes(int code, bool expected) =>
        Assert.Equal(expected, ConcurrencyGuard.IsTransient(new AppLockException("basau:test", code)));

    [Fact]
    public async Task NonTransientError_IsNotRetried()
    {
        await using var db = TestDbContextFactory.Create();
        var calls = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ConcurrencyGuard.RunSerializableAsync<int>(db, () =>
            {
                calls++;
                throw new InvalidOperationException("nghiệp vụ");
            }, "busy", _ => Task.CompletedTask));
        Assert.Equal(1, calls);
    }
}
