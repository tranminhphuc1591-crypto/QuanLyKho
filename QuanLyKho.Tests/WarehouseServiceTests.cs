using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.Services;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Tests;

public class WarehouseServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;

    public WarehouseServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        SeedBasicData();
    }

    private void SeedBasicData()
    {
        var hasher = new PasswordHasherService();
        _context.Users.Add(new User
        {
            UserID = 1,
            Username = "staff",
            PasswordHash = hasher.HashPassword("Staff@123"),
            FullName = "Nhân viên kho",
            Role = UserRoles.Staff,
            IsActive = true
        });
        _context.Categories.Add(new Category { CategoryID = 1, CategoryName = "Phụ kiện" });
        _context.Suppliers.Add(new Supplier { SupplierID = 1, SupplierName = "NCC Test" });
        _context.Products.Add(new Product
        {
            ProductID = 1,
            SKU = "SP01",
            ProductName = "Chuột không dây",
            CategoryID = 1,
            Unit = "Cái",
            ImportPrice = 100000,
            ExportPrice = 150000,
            StockQuantity = 10,
            MinStockLevel = 5
        });
        _context.SaveChanges();
    }

    [Fact]
    public void PasswordHasher_ShouldVerifyCorrectPassword_AndRejectWrongPassword()
    {
        var hasher = new PasswordHasherService();
        string hash = hasher.HashPassword("Admin@123");

        Assert.True(hasher.VerifyPassword("Admin@123", hash));
        Assert.False(hasher.VerifyPassword("WrongPass", hash));
    }

    [Fact]
    public async Task CreateImportAsync_ShouldIncreaseStock_AndGenerateSequentialCode()
    {
        var service = new InventoryService(_context);
        var model = new CreateImportReceiptViewModel
        {
            SupplierID = 1,
            Items = new List<ReceiptItemInputViewModel>
            {
                new() { ProductID = 1, Quantity = 15, UnitPrice = 100000 }
            }
        };

        var result = await service.CreateImportAsync(model, userId: 1);

        Assert.True(result.Success);
        var product = await _context.Products.FindAsync(1);
        Assert.Equal(25, product!.StockQuantity);
        var receipt = await _context.ImportReceipts.FindAsync(result.ImportId);
        Assert.Equal("PN-001", receipt!.ReceiptCode);
    }

    [Fact]
    public async Task CreateExportAsync_WhenExceedingStock_ShouldRollback_AndKeepStockUnchanged()
    {
        var service = new InventoryService(_context);
        var model = new CreateExportReceiptViewModel
        {
            ReceiverName = "Khách A",
            Items = new List<ReceiptItemInputViewModel>
            {
                new() { ProductID = 1, Quantity = 999, UnitPrice = 150000 }
            }
        };

        var result = await service.CreateExportAsync(model, userId: 1, completeImmediately: true);

        Assert.False(result.Success);
        Assert.Contains("Không đủ tồn kho", result.Message);
        var product = await _context.Products.FindAsync(1);
        Assert.Equal(10, product!.StockQuantity);
        Assert.Equal(0, await _context.ExportReceipts.CountAsync());
    }

    [Fact]
    public async Task UserPendingExport_ApproveAndReject_ShouldBehaveCorrectly()
    {
        var service = new InventoryService(_context);

        // User tạo yêu cầu xuất 4 cái -> Pending, chưa trừ kho
        var req1 = await service.CreateExportAsync(new CreateExportReceiptViewModel
        {
            ReceiverName = "Phòng IT",
            Items = new List<ReceiptItemInputViewModel> { new() { ProductID = 1, Quantity = 4, UnitPrice = 150000 } }
        }, userId: 1, completeImmediately: false);

        Assert.True(req1.Success);
        Assert.Equal(10, (await _context.Products.FindAsync(1))!.StockQuantity);

        // Staff duyệt -> Completed, trừ kho còn 6
        var approveRes = await service.ApproveExportAsync(req1.ExportId!.Value);
        Assert.True(approveRes.Success);
        Assert.Equal(6, (await _context.Products.FindAsync(1))!.StockQuantity);

        // User tạo yêu cầu khác -> Staff từ chối kèm lý do -> Cancelled, kho vẫn là 6
        var req2 = await service.CreateExportAsync(new CreateExportReceiptViewModel
        {
            ReceiverName = "Phòng Sale",
            Items = new List<ReceiptItemInputViewModel> { new() { ProductID = 1, Quantity = 2, UnitPrice = 150000 } }
        }, userId: 1, completeImmediately: false);

        var rejectRes = await service.RejectExportAsync(req2.ExportId!.Value, "Hết hạn mức tháng");
        Assert.True(rejectRes.Success);
        var rejectedReceipt = await _context.ExportReceipts.FindAsync(req2.ExportId.Value);
        Assert.Equal(ReceiptStatuses.Cancelled, rejectedReceipt!.Status);
        Assert.Contains("Hết hạn mức tháng", rejectedReceipt.Note);
        Assert.Equal(6, (await _context.Products.FindAsync(1))!.StockQuantity);
    }

    [Fact]
    public async Task ReportService_ShouldCalculateOpeningAndEndingStockAccurately()
    {
        // Hiện tại StockQuantity = 10.
        // Giả sử ngày 10 nhập 5 cái, ngày 20 (sau kỳ báo cáo 01..15) xuất 2 cái.
        // Như vậy tại ngày 15: EndingStock = 10 + 2 = 12; OpeningStock = 12 - 5 = 7.
        _context.ImportReceipts.Add(new ImportReceipt
        {
            ReceiptCode = "PN-TEST",
            SupplierID = 1,
            CreatedBy = 1,
            ImportDate = new DateTime(2026, 12, 10),
            Status = ReceiptStatuses.Completed,
            TotalAmount = 500000,
            ImportDetails = new List<ImportDetail> { new() { ProductID = 1, Quantity = 5, UnitPrice = 100000 } }
        });
        _context.ExportReceipts.Add(new ExportReceipt
        {
            ReceiptCode = "PX-TEST",
            ReceiverName = "Khách B",
            CreatedBy = 1,
            ExportDate = new DateTime(2026, 12, 20),
            Status = ReceiptStatuses.Completed,
            TotalAmount = 300000,
            ExportDetails = new List<ExportDetail> { new() { ProductID = 1, Quantity = 2, UnitPrice = 150000 } }
        });
        await _context.SaveChangesAsync();

        var reportService = new ReportService(_context);
        var report = await reportService.GetInventoryReportAsync(new DateTime(2026, 12, 1), new DateTime(2026, 12, 15), null);

        var row = Assert.Single(report.Rows);
        Assert.Equal(7, row.OpeningStock);
        Assert.Equal(5, row.TotalImported);
        Assert.Equal(0, row.TotalExported);
        Assert.Equal(12, row.EndingStock);
        Assert.Equal(row.EndingStock, row.OpeningStock + row.TotalImported - row.TotalExported);
    }

    [Fact]
    public async Task AdjustStockAsync_ShouldUpdateProductStock_AndCreateAuditRecord()
    {
        var service = new InventoryService(_context);
        var res = await service.AdjustStockAsync(new AdjustStockViewModel
        {
            ProductID = 1,
            NewQuantity = 8,
            Reason = "Hàng vỡ khi vận chuyển"
        }, userId: 1);

        Assert.True(res.Success);
        var product = await _context.Products.FindAsync(1);
        Assert.Equal(8, product!.StockQuantity);

        var adj = await _context.StockAdjustments.FirstOrDefaultAsync(a => a.ProductID == 1);
        Assert.NotNull(adj);
        Assert.Equal(10, adj!.OldQuantity);
        Assert.Equal(8, adj.NewQuantity);
        Assert.Equal(-2, adj.Difference);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
