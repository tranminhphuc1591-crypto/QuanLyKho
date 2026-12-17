using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Services;

public class ReportService
{
    private readonly AppDbContext _context;

    public ReportService(AppDbContext context)
    {
        _context = context;
    }

    // Tổng hợp số liệu KPI, danh sách hàng sắp hết và dữ liệu biểu đồ Nhập–Xuất trong tháng
    public async Task<DashboardViewModel> GetDashboardDataAsync()
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var products = await _context.Products
            .Include(p => p.Category)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

        var lowStock = products
            .Where(p => p.StockQuantity <= p.MinStockLevel)
            .ToList();

        var monthlyImports = await _context.ImportReceipts
            .Where(r => r.Status == ReceiptStatuses.Completed && r.ImportDate >= monthStart && r.ImportDate < monthEnd)
            .Select(r => new { r.ImportDate, r.TotalAmount })
            .ToListAsync();

        var monthlyExports = await _context.ExportReceipts
            .Where(r => r.Status == ReceiptStatuses.Completed && r.ExportDate >= monthStart && r.ExportDate < monthEnd)
            .Select(r => new { r.ExportDate, r.TotalAmount })
            .ToListAsync();

        int pendingExports = await _context.ExportReceipts
            .CountAsync(r => r.Status == ReceiptStatuses.Pending);

        int daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
        var labels = new List<string>(daysInMonth);
        var importValues = new List<decimal>(daysInMonth);
        var exportValues = new List<decimal>(daysInMonth);

        var importByDay = monthlyImports
            .GroupBy(x => x.ImportDate.Day)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount));

        var exportByDay = monthlyExports
            .GroupBy(x => x.ExportDate.Day)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalAmount));

        for (int day = 1; day <= daysInMonth; day++)
        {
            decimal impVal = importByDay.GetValueOrDefault(day, 0m);
            decimal expVal = exportByDay.GetValueOrDefault(day, 0m);
            if (impVal > 0 || expVal > 0 || day == now.Day)
            {
                labels.Add($"{day:D2}/{now.Month:D2}");
                importValues.Add(impVal);
                exportValues.Add(expVal);
            }
        }

        return new DashboardViewModel
        {
            TotalProducts = products.Count,
            TotalStockQuantity = products.Sum(p => p.StockQuantity),
            TotalInventoryValue = products.Sum(p => p.StockQuantity * p.ImportPrice),
            LowStockCount = lowStock.Count,
            MonthlyImportValue = monthlyImports.Sum(x => x.TotalAmount),
            MonthlyExportValue = monthlyExports.Sum(x => x.TotalAmount),
            PendingExportsCount = pendingExports,
            LowStockProducts = lowStock,
            ChartLabels = labels,
            ChartImportValues = importValues,
            ChartExportValues = exportValues
        };
    }

    // Dữ liệu Bảng điều khiển riêng cho Người dùng (chỉ thống kê hàng có sẵn và các phiếu của chính họ)
    public async Task<UserDashboardViewModel> GetUserDashboardDataAsync(int userId)
    {
        int availableProducts = await _context.Products.CountAsync(p => p.StockQuantity > 0);

        var myExports = await _context.ExportReceipts
            .Where(r => r.CreatedBy == userId)
            .OrderByDescending(r => r.ExportDate)
            .ToListAsync();

        return new UserDashboardViewModel
        {
            AvailableProductsCount = availableProducts,
            MyTotalRequests = myExports.Count,
            MyPendingRequests = myExports.Count(r => r.Status == ReceiptStatuses.Pending),
            MyCompletedRequests = myExports.Count(r => r.Status == ReceiptStatuses.Completed),
            MyRecentRequests = myExports.Take(8).ToList()
        };
    }

    // Dữ liệu Bảng điều khiển riêng cho Nhân viên kho (tập trung phiếu chờ duyệt, hàng sắp hết và số lượng phiếu vận hành)
    public async Task<StaffDashboardViewModel> GetStaffDashboardDataAsync()
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var products = await _context.Products
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

        var lowStock = products.Where(p => p.StockQuantity <= p.MinStockLevel).ToList();

        var pendingExports = await _context.ExportReceipts
            .Include(r => r.Creator)
            .Where(r => r.Status == ReceiptStatuses.Pending)
            .OrderByDescending(r => r.ExportDate)
            .ToListAsync();

        int monthlyImports = await _context.ImportReceipts
            .CountAsync(r => r.Status == ReceiptStatuses.Completed && r.ImportDate >= monthStart && r.ImportDate < monthEnd);

        int monthlyExports = await _context.ExportReceipts
            .CountAsync(r => r.Status == ReceiptStatuses.Completed && r.ExportDate >= monthStart && r.ExportDate < monthEnd);

        return new StaffDashboardViewModel
        {
            TotalProducts = products.Count,
            TotalStockQuantity = products.Sum(p => p.StockQuantity),
            LowStockCount = lowStock.Count,
            PendingExportsCount = pendingExports.Count,
            MonthlyImportCount = monthlyImports,
            MonthlyExportCount = monthlyExports,
            PendingExportReceipts = pendingExports,
            LowStockProducts = lowStock
        };
    }

    // Thống kê Nhập–Xuất–Tồn theo khoảng ngày và loại hàng
    public async Task<InventoryReportFilterViewModel> GetInventoryReportAsync(DateTime fromDate, DateTime toDate, int? categoryId)
    {
        var start = fromDate.Date;
        var endExclusive = toDate.Date.AddDays(1);

        var productsQuery = _context.Products
            .Include(p => p.Category)
            .AsQueryable();

        if (categoryId.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.CategoryID == categoryId.Value);
        }

        var products = await productsQuery
            .OrderBy(p => p.SKU)
            .ToListAsync();

        var importAgg = await _context.ImportDetails
            .Where(d => d.ImportReceipt != null
                && d.ImportReceipt.Status == ReceiptStatuses.Completed
                && d.ImportReceipt.ImportDate >= start
                && d.ImportReceipt.ImportDate < endExclusive)
            .GroupBy(d => d.ProductID)
            .Select(g => new
            {
                ProductID = g.Key,
                Qty = g.Sum(x => x.Quantity),
                Amount = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .ToDictionaryAsync(x => x.ProductID);

        var exportAgg = await _context.ExportDetails
            .Where(d => d.ExportReceipt != null
                && d.ExportReceipt.Status == ReceiptStatuses.Completed
                && d.ExportReceipt.ExportDate >= start
                && d.ExportReceipt.ExportDate < endExclusive)
            .GroupBy(d => d.ProductID)
            .Select(g => new
            {
                ProductID = g.Key,
                Qty = g.Sum(x => x.Quantity),
                Amount = g.Sum(x => x.Quantity * x.UnitPrice)
            })
            .ToDictionaryAsync(x => x.ProductID);

        // Tính nhập/xuất phát sinh SAU ngày kết thúc kỳ để quy đổi chính xác Tồn cuối kỳ & Tồn đầu kỳ
        var importAfterEnd = await _context.ImportDetails
            .Where(d => d.ImportReceipt != null
                && d.ImportReceipt.Status == ReceiptStatuses.Completed
                && d.ImportReceipt.ImportDate >= endExclusive)
            .GroupBy(d => d.ProductID)
            .Select(g => new { ProductID = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ProductID, x => x.Qty);

        var exportAfterEnd = await _context.ExportDetails
            .Where(d => d.ExportReceipt != null
                && d.ExportReceipt.Status == ReceiptStatuses.Completed
                && d.ExportReceipt.ExportDate >= endExclusive)
            .GroupBy(d => d.ProductID)
            .Select(g => new { ProductID = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ProductID, x => x.Qty);

        var rows = products.Select(p =>
        {
            importAgg.TryGetValue(p.ProductID, out var imp);
            exportAgg.TryGetValue(p.ProductID, out var exp);
            int impInPeriod = imp?.Qty ?? 0;
            int expInPeriod = exp?.Qty ?? 0;
            int endingStock = p.StockQuantity
                - importAfterEnd.GetValueOrDefault(p.ProductID, 0)
                + exportAfterEnd.GetValueOrDefault(p.ProductID, 0);
            int openingStock = endingStock - impInPeriod + expInPeriod;

            return new InventoryReportRowViewModel
            {
                ProductID = p.ProductID,
                SKU = p.SKU,
                ProductName = p.ProductName,
                CategoryName = p.Category?.CategoryName ?? string.Empty,
                Unit = p.Unit,
                OpeningStock = openingStock,
                TotalImported = impInPeriod,
                TotalImportAmount = imp?.Amount ?? 0m,
                TotalExported = expInPeriod,
                TotalExportAmount = exp?.Amount ?? 0m,
                EndingStock = endingStock,
                CurrentStock = p.StockQuantity,
                MinStockLevel = p.MinStockLevel
            };
        }).ToList();

        return new InventoryReportFilterViewModel
        {
            FromDate = start,
            ToDate = toDate.Date,
            CategoryID = categoryId,
            Rows = rows
        };
    }

    // Xuất file CSV chuẩn UTF-8 BOM để mở trực tiếp trên Excel không bị lỗi font tiếng Việt
    public byte[] ExportInventoryCsvBytes(InventoryReportFilterViewModel report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Ma SKU,Ten hang hoa,Loai hang,Don vi,Ton dau ky,Tong nhap,Gia tri nhap (VND),Tong xuat,Gia tri xuat (VND),Ton cuoi ky,Muc toi thieu");

        foreach (var r in report.Rows)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(r.SKU),
                EscapeCsv(r.ProductName),
                EscapeCsv(r.CategoryName),
                EscapeCsv(r.Unit),
                r.OpeningStock.ToString(CultureInfo.InvariantCulture),
                r.TotalImported.ToString(CultureInfo.InvariantCulture),
                r.TotalImportAmount.ToString("0.##", CultureInfo.InvariantCulture),
                r.TotalExported.ToString(CultureInfo.InvariantCulture),
                r.TotalExportAmount.ToString("0.##", CultureInfo.InvariantCulture),
                r.EndingStock.ToString(CultureInfo.InvariantCulture),
                r.MinStockLevel.ToString(CultureInfo.InvariantCulture)));
        }

        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] content = Encoding.UTF8.GetBytes(sb.ToString());
        byte[] result = new byte[preamble.Length + content.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(content, 0, result, preamble.Length, content.Length);
        return result;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }
}
