using DoAnLTW.Services;

namespace DoAnLTW.Tests.Services;

public class AccountConnectionTrackerTests
{
    [Fact]
    public void AbortAccount_OnlyClosesCurrentConnectionsForThatAccount()
    {
        var tracker = new AccountConnectionTracker();
        var closed = new List<string>();
        tracker.Register(7, "notification", () => closed.Add("notification"));
        tracker.Register(7, "support", () => closed.Add("support"));
        tracker.Register(8, "other", () => closed.Add("other"));
        tracker.AbortAccount(7);
        tracker.AbortAccount(7);
        Assert.Equal(["notification", "support"], closed.Order());
        tracker.AbortAccount(8);
        Assert.Contains("other", closed);
    }
}
