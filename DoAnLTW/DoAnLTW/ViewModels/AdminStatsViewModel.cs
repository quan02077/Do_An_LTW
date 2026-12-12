namespace DoAnLTW.ViewModels;

public record RevenuePoint(DateTime Date, decimal Revenue);
public record RankedProduct(int Id, string Name, int Quantity);
public record RankedCustomer(int Id, string Name, decimal Spending);
public record LowStockProduct(int Id, string Name, int Quantity);

public class AdminStatsViewModel
{
    public int Days { get; set; } = 30;
    public decimal TotalRevenue { get; set; }
    public int OrdersToday { get; set; }
    public int OrdersThisMonth { get; set; }
    public int Pending { get; set; }
    public int Shipping { get; set; }
    public int Completed { get; set; }
    public int Cancelled { get; set; }
    public int CustomerCount { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public decimal CancellationRate => Pending + Shipping + Completed + Cancelled == 0 ? 0 :
        100m * Cancelled / (Pending + Shipping + Completed + Cancelled);
    public List<RevenuePoint> DailyRevenue { get; set; } = [];
    public List<RevenuePoint> MonthlyRevenue { get; set; } = [];
    public List<RankedProduct> TopProducts { get; set; } = [];
    public List<RankedCustomer> TopCustomers { get; set; } = [];
    public List<LowStockProduct> LowStockProducts { get; set; } = [];
}
