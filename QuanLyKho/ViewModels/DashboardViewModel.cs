using QuanLyKho.Models;

namespace QuanLyKho.ViewModels;

public class DashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalStockQuantity { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public int LowStockCount { get; set; }
    public decimal MonthlyImportValue { get; set; }
    public decimal MonthlyExportValue { get; set; }
    public int PendingExportsCount { get; set; }

    public List<Product> LowStockProducts { get; set; } = new();
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartImportValues { get; set; } = new();
    public List<decimal> ChartExportValues { get; set; } = new();
}

public class UserDashboardViewModel
{
    public int AvailableProductsCount { get; set; }
    public int MyTotalRequests { get; set; }
    public int MyPendingRequests { get; set; }
    public int MyCompletedRequests { get; set; }
    public List<ExportReceipt> MyRecentRequests { get; set; } = new();
}

public class StaffDashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalStockQuantity { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public int LowStockCount { get; set; }
    public int PendingExportsCount { get; set; }
    public int MonthlyImportCount { get; set; }
    public int MonthlyExportCount { get; set; }
    public List<ExportReceipt> PendingExportReceipts { get; set; } = new();
    public List<Product> LowStockProducts { get; set; } = new();
}
