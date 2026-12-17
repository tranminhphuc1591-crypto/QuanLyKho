using Microsoft.EntityFrameworkCore;
using QuanLyKho.Models;
using QuanLyKho.Services;

namespace QuanLyKho.Data;

public static class DbInitializer
{
    // Tự động áp dụng Migration và nạp dữ liệu mẫu ban đầu nếu CSDL chưa có tài khoản nào
    public static async Task InitializeAsync(AppDbContext context, PasswordHasherService passwordHasher)
    {
        await context.Database.MigrateAsync();

        if (await context.Users.AnyAsync())
        {
            return;
        }

        var admin = new User
        {
            Username = "admin",
            PasswordHash = passwordHasher.HashPassword("Admin@123"),
            FullName = "Quản trị viên Hệ thống",
            Role = UserRoles.Admin,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        var staff = new User
        {
            Username = "staff",
            PasswordHash = passwordHasher.HashPassword("Staff@123"),
            FullName = "Nguyễn Văn Kho",
            Role = UserRoles.Staff,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        var normalUser = new User
        {
            Username = "user",
            PasswordHash = passwordHasher.HashPassword("User@123"),
            FullName = "Trần Thị Kinh Doanh",
            Role = UserRoles.User,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        context.Users.AddRange(admin, staff, normalUser);
        await context.SaveChangesAsync();

        var cat1 = new Category { CategoryName = "Thiết bị văn phòng", Description = "Máy in, máy scan, giấy in và thiết bị hành chính" };
        var cat2 = new Category { CategoryName = "Phụ kiện máy tính", Description = "Chuột, bàn phím, tai nghe, cáp kết nối" };
        var cat3 = new Category { CategoryName = "Thiết bị mạng", Description = "Router Wi-Fi, Switch, dây mạng" };
        var cat4 = new Category { CategoryName = "Lưu trữ & Linh kiện", Description = "Ổ cứng SSD, RAM, USB" };
        context.Categories.AddRange(cat1, cat2, cat3, cat4);
        await context.SaveChangesAsync();

        var sup1 = new Supplier
        {
            SupplierName = "Công ty TNHH Công nghệ Việt Phát",
            Phone = "0901234567",
            Email = "kinhdoanh@vietphat.vn",
            Address = "123 Nguyễn Văn Cừ, Quận 5, TP.HCM"
        };
        var sup2 = new Supplier
        {
            SupplierName = "Nhà phân phối Minh Anh Tech",
            Phone = "0912345678",
            Email = "sales@minhanhtech.vn",
            Address = "45 Cầu Giấy, Hà Nội"
        };
        var sup3 = new Supplier
        {
            SupplierName = "Công ty CP Thiết bị Văn phòng Á Châu",
            Phone = "0987654321",
            Email = "lienhe@achauoffice.vn",
            Address = "88 Lê Lợi, Quận 1, TP.HCM"
        };
        context.Suppliers.AddRange(sup1, sup2, sup3);
        await context.SaveChangesAsync();

        var products = new List<Product>
        {
            new() { SKU = "SP01", ProductName = "Chuột không dây Logitech M331", CategoryID = cat2.CategoryID, Unit = "Cái", ImportPrice = 250000, ExportPrice = 350000, StockQuantity = 45, MinStockLevel = 10 },
            new() { SKU = "SP02", ProductName = "Bàn phím cơ DareU EK87", CategoryID = cat2.CategoryID, Unit = "Cái", ImportPrice = 480000, ExportPrice = 650000, StockQuantity = 28, MinStockLevel = 10 },
            new() { SKU = "SP03", ProductName = "Giấy in A4 Double A 80gsm", CategoryID = cat1.CategoryID, Unit = "Ram", ImportPrice = 72000, ExportPrice = 95000, StockQuantity = 6, MinStockLevel = 15 }, // Sắp hết
            new() { SKU = "SP04", ProductName = "Mực in Canon 325 chính hãng", CategoryID = cat1.CategoryID, Unit = "Hộp", ImportPrice = 850000, ExportPrice = 1150000, StockQuantity = 18, MinStockLevel = 5 },
            new() { SKU = "SP05", ProductName = "Router Wi-Fi TP-Link Archer C6", CategoryID = cat3.CategoryID, Unit = "Chiếc", ImportPrice = 620000, ExportPrice = 850000, StockQuantity = 22, MinStockLevel = 8 },
            new() { SKU = "SP06", ProductName = "Switch chia mạng 8 cổng Gigabit", CategoryID = cat3.CategoryID, Unit = "Chiếc", ImportPrice = 340000, ExportPrice = 490000, StockQuantity = 4, MinStockLevel = 10 }, // Sắp hết
            new() { SKU = "SP07", ProductName = "Ổ cứng SSD Kingston 500GB NVMe", CategoryID = cat4.CategoryID, Unit = "Chiếc", ImportPrice = 790000, ExportPrice = 1050000, StockQuantity = 32, MinStockLevel = 10 },
            new() { SKU = "SP08", ProductName = "RAM DDR4 8GB 3200MHz", CategoryID = cat4.CategoryID, Unit = "Thanh", ImportPrice = 420000, ExportPrice = 580000, StockQuantity = 40, MinStockLevel = 12 },
            new() { SKU = "SP09", ProductName = "USB SanDisk 64GB USB 3.0", CategoryID = cat4.CategoryID, Unit = "Cái", ImportPrice = 135000, ExportPrice = 195000, StockQuantity = 5, MinStockLevel = 15 }, // Sắp hết
            new() { SKU = "SP10", ProductName = "Cáp HDMI 2.0 Ugreen 3m", CategoryID = cat2.CategoryID, Unit = "Sợi", ImportPrice = 110000, ExportPrice = 170000, StockQuantity = 50, MinStockLevel = 15 }
        };
        context.Products.AddRange(products);
        await context.SaveChangesAsync();

        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var pn1 = new ImportReceipt
        {
            ReceiptCode = "PN-001",
            SupplierID = sup1.SupplierID,
            CreatedBy = admin.UserID,
            ImportDate = monthStart.AddDays(1).AddHours(9),
            Status = ReceiptStatuses.Completed,
            Note = "Nhập hàng đầu tháng - phụ kiện máy tính",
            ImportDetails = new List<ImportDetail>
            {
                new() { ProductID = products[0].ProductID, Quantity = 30, UnitPrice = 250000 },
                new() { ProductID = products[1].ProductID, Quantity = 20, UnitPrice = 480000 }
            }
        };
        pn1.TotalAmount = pn1.ImportDetails.Sum(d => d.Quantity * d.UnitPrice);

        var pn2 = new ImportReceipt
        {
            ReceiptCode = "PN-002",
            SupplierID = sup2.SupplierID,
            CreatedBy = staff.UserID,
            ImportDate = monthStart.AddDays(5).AddHours(14),
            Status = ReceiptStatuses.Completed,
            Note = "Nhập thiết bị mạng và lưu trữ",
            ImportDetails = new List<ImportDetail>
            {
                new() { ProductID = products[4].ProductID, Quantity = 15, UnitPrice = 620000 },
                new() { ProductID = products[6].ProductID, Quantity = 20, UnitPrice = 790000 },
                new() { ProductID = products[7].ProductID, Quantity = 25, UnitPrice = 420000 }
            }
        };
        pn2.TotalAmount = pn2.ImportDetails.Sum(d => d.Quantity * d.UnitPrice);

        var pn3 = new ImportReceipt
        {
            ReceiptCode = "PN-003",
            SupplierID = sup3.SupplierID,
            CreatedBy = staff.UserID,
            ImportDate = now.Date.AddHours(10),
            Status = ReceiptStatuses.Completed,
            Note = "Nhập bổ sung văn phòng phẩm",
            ImportDetails = new List<ImportDetail>
            {
                new() { ProductID = products[2].ProductID, Quantity = 20, UnitPrice = 72000 },
                new() { ProductID = products[3].ProductID, Quantity = 10, UnitPrice = 850000 }
            }
        };
        pn3.TotalAmount = pn3.ImportDetails.Sum(d => d.Quantity * d.UnitPrice);

        context.ImportReceipts.AddRange(pn1, pn2, pn3);

        var px1 = new ExportReceipt
        {
            ReceiptCode = "PX-001",
            ReceiverName = "Phòng Hành chính - Nhân sự",
            CreatedBy = staff.UserID,
            ExportDate = monthStart.AddDays(3).AddHours(10),
            Status = ReceiptStatuses.Completed,
            Note = "Xuất trang bị thiết bị văn phòng",
            ExportDetails = new List<ExportDetail>
            {
                new() { ProductID = products[0].ProductID, Quantity = 10, UnitPrice = 350000 },
                new() { ProductID = products[2].ProductID, Quantity = 15, UnitPrice = 95000 }
            }
        };
        px1.TotalAmount = px1.ExportDetails.Sum(d => d.Quantity * d.UnitPrice);

        var px2 = new ExportReceipt
        {
            ReceiptCode = "PX-002",
            ReceiverName = "Đại lý Hoàng Gia",
            CreatedBy = admin.UserID,
            ExportDate = now.Date.AddHours(11),
            Status = ReceiptStatuses.Completed,
            Note = "Xuất bán đơn hàng sỉ",
            ExportDetails = new List<ExportDetail>
            {
                new() { ProductID = products[6].ProductID, Quantity = 8, UnitPrice = 1050000 },
                new() { ProductID = products[7].ProductID, Quantity = 10, UnitPrice = 580000 }
            }
        };
        px2.TotalAmount = px2.ExportDetails.Sum(d => d.Quantity * d.UnitPrice);

        var px3 = new ExportReceipt
        {
            ReceiptCode = "PX-003",
            ReceiverName = "Khách hàng Công ty Tân Tiến",
            CreatedBy = normalUser.UserID,
            ExportDate = now,
            Status = ReceiptStatuses.Pending,
            Note = "Yêu cầu xuất hàng chờ nhân viên kho duyệt",
            ExportDetails = new List<ExportDetail>
            {
                new() { ProductID = products[1].ProductID, Quantity = 5, UnitPrice = 650000 },
                new() { ProductID = products[9].ProductID, Quantity = 10, UnitPrice = 170000 }
            }
        };
        px3.TotalAmount = px3.ExportDetails.Sum(d => d.Quantity * d.UnitPrice);

        context.ExportReceipts.AddRange(px1, px2, px3);
        await context.SaveChangesAsync();
    }
}
