using System.Data;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Services;

public class InventoryService
{
    private readonly AppDbContext _context;

    public InventoryService(AppDbContext context)
    {
        _context = context;
    }

    // Lập phiếu nhập kho: lưu phiếu + chi tiết + cộng tồn kho trong Transaction Serializable
    public async Task<(bool Success, string Message, int? ImportId)> CreateImportAsync(CreateImportReceiptViewModel model, int userId)
    {
        var validItems = model.Items
            .Where(i => i.ProductID > 0)
            .ToList();

        if (validItems.Count == 0)
        {
            return (false, "Vui lòng chọn ít nhất một mặt hàng để nhập kho.", null);
        }

        if (validItems.Any(i => i.Quantity <= 0 || i.UnitPrice < 0))
        {
            return (false, "Số lượng phải lớn hơn 0 và đơn giá không được âm.", null);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var supplierExists = await _context.Suppliers.AnyAsync(s => s.SupplierID == model.SupplierID);
            if (!supplierExists)
            {
                await transaction.RollbackAsync();
                return (false, "Nhà cung cấp không tồn tại.", null);
            }

            var productIds = validItems.Select(i => i.ProductID).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductID))
                .ToDictionaryAsync(p => p.ProductID);

            if (products.Count != productIds.Count)
            {
                await transaction.RollbackAsync();
                return (false, "Có sản phẩm không tồn tại trong hệ thống.", null);
            }

            string receiptCode = await GenerateNextCodeAsync("PN-", isImport: true);

            var receipt = new ImportReceipt
            {
                ReceiptCode = receiptCode,
                SupplierID = model.SupplierID,
                CreatedBy = userId,
                ImportDate = DateTime.Now,
                Status = ReceiptStatuses.Completed,
                Note = model.Note?.Trim(),
                TotalAmount = validItems.Sum(i => i.Quantity * i.UnitPrice),
                ImportDetails = validItems.Select(i => new ImportDetail
                {
                    ProductID = i.ProductID,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            };

            foreach (var group in validItems.GroupBy(i => i.ProductID))
            {
                var product = products[group.Key];
                product.StockQuantity += group.Sum(x => x.Quantity);
            }

            _context.ImportReceipts.Add(receipt);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Đã lập phiếu nhập kho {receipt.ReceiptCode} thành công.", receipt.ImportID);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Lỗi khi lập phiếu nhập kho: {ex.Message}", null);
        }
    }

    // Hủy phiếu nhập (Admin): kiểm tra tồn kho hiện tại đủ trừ lại mới cho hủy
    public async Task<(bool Success, string Message)> CancelImportAsync(int importId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var receipt = await _context.ImportReceipts
                .Include(r => r.ImportDetails)
                .FirstOrDefaultAsync(r => r.ImportID == importId);

            if (receipt == null)
            {
                await transaction.RollbackAsync();
                return (false, "Không tìm thấy phiếu nhập kho.");
            }

            if (receipt.Status == ReceiptStatuses.Cancelled)
            {
                await transaction.RollbackAsync();
                return (false, "Phiếu nhập này đã được hủy trước đó.");
            }

            var productIds = receipt.ImportDetails.Select(d => d.ProductID).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductID))
                .ToDictionaryAsync(p => p.ProductID);

            foreach (var group in receipt.ImportDetails.GroupBy(d => d.ProductID))
            {
                var product = products[group.Key];
                int importedQty = group.Sum(x => x.Quantity);
                if (product.StockQuantity < importedQty)
                {
                    await transaction.RollbackAsync();
                    return (false, $"Không thể hủy phiếu {receipt.ReceiptCode}: sản phẩm '{product.ProductName}' ({product.SKU}) chỉ còn {product.StockQuantity} {product.Unit}, nhỏ hơn số lượng đã nhập ({importedQty}).");
                }
            }

            foreach (var group in receipt.ImportDetails.GroupBy(d => d.ProductID))
            {
                products[group.Key].StockQuantity -= group.Sum(x => x.Quantity);
            }

            receipt.Status = ReceiptStatuses.Cancelled;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Đã hủy phiếu nhập {receipt.ReceiptCode} và cập nhật lại tồn kho.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Lỗi khi hủy phiếu nhập: {ex.Message}");
        }
    }

    // Lập phiếu xuất kho: User tạo trạng thái Pending (chưa trừ kho); Staff/Admin xuất ngay (Completed) và kiểm tra chống âm kho
    public async Task<(bool Success, string Message, int? ExportId)> CreateExportAsync(CreateExportReceiptViewModel model, int userId, bool completeImmediately)
    {
        var validItems = model.Items
            .Where(i => i.ProductID > 0)
            .ToList();

        if (validItems.Count == 0)
        {
            return (false, "Vui lòng chọn ít nhất một mặt hàng để xuất kho.", null);
        }

        if (validItems.Any(i => i.Quantity <= 0 || i.UnitPrice < 0))
        {
            return (false, "Số lượng phải lớn hơn 0 và đơn giá không được âm.", null);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var productIds = validItems.Select(i => i.ProductID).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductID))
                .ToDictionaryAsync(p => p.ProductID);

            if (products.Count != productIds.Count)
            {
                await transaction.RollbackAsync();
                return (false, "Có sản phẩm không tồn tại trong hệ thống.", null);
            }

            if (completeImmediately)
            {
                foreach (var group in validItems.GroupBy(i => i.ProductID))
                {
                    var product = products[group.Key];
                    int requestedQty = group.Sum(x => x.Quantity);
                    if (requestedQty > product.StockQuantity)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"Không đủ tồn kho: sản phẩm '{product.ProductName}' ({product.SKU}) chỉ còn {product.StockQuantity} {product.Unit}, không thể xuất {requestedQty}.", null);
                    }
                }

                foreach (var group in validItems.GroupBy(i => i.ProductID))
                {
                    products[group.Key].StockQuantity -= group.Sum(x => x.Quantity);
                }
            }

            string receiptCode = await GenerateNextCodeAsync("PX-", isImport: false);

            var receipt = new ExportReceipt
            {
                ReceiptCode = receiptCode,
                ReceiverName = model.ReceiverName.Trim(),
                ReceiverPhone = model.ReceiverPhone?.Trim(),
                ReceiverAddress = model.ReceiverAddress?.Trim(),
                CreatedBy = userId,
                ExportDate = DateTime.Now,
                Status = completeImmediately ? ReceiptStatuses.Completed : ReceiptStatuses.Pending,
                Note = model.Note?.Trim(),
                TotalAmount = validItems.Sum(i => i.Quantity * i.UnitPrice),
                ExportDetails = validItems.Select(i => new ExportDetail
                {
                    ProductID = i.ProductID,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            };

            _context.ExportReceipts.Add(receipt);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            string msg = completeImmediately
                ? $"Đã lập và hoàn tất phiếu xuất kho {receipt.ReceiptCode}."
                : $"Đã gửi yêu cầu xuất kho {receipt.ReceiptCode} (đang chờ duyệt).";

            return (true, msg, receipt.ExportID);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Lỗi khi lập phiếu xuất kho: {ex.Message}", null);
        }
    }

    // Duyệt phiếu xuất Pending (Staff/Admin): đọc lại tồn kho mới nhất, nếu vượt tồn thì rollback ngay
    public async Task<(bool Success, string Message)> ApproveExportAsync(int exportId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var receipt = await _context.ExportReceipts
                .Include(r => r.ExportDetails)
                .FirstOrDefaultAsync(r => r.ExportID == exportId);

            if (receipt == null)
            {
                await transaction.RollbackAsync();
                return (false, "Không tìm thấy phiếu xuất kho.");
            }

            if (receipt.Status != ReceiptStatuses.Pending)
            {
                await transaction.RollbackAsync();
                return (false, "Chỉ có thể duyệt phiếu xuất đang ở trạng thái Chờ duyệt.");
            }

            var productIds = receipt.ExportDetails.Select(d => d.ProductID).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductID))
                .ToDictionaryAsync(p => p.ProductID);

            foreach (var group in receipt.ExportDetails.GroupBy(d => d.ProductID))
            {
                var product = products[group.Key];
                int requestedQty = group.Sum(x => x.Quantity);
                if (requestedQty <= 0 || requestedQty > product.StockQuantity)
                {
                    await transaction.RollbackAsync();
                    return (false, $"Duyệt thất bại: sản phẩm '{product.ProductName}' ({product.SKU}) chỉ còn {product.StockQuantity} {product.Unit}, không đủ để xuất {requestedQty}.");
                }
            }

            foreach (var group in receipt.ExportDetails.GroupBy(d => d.ProductID))
            {
                products[group.Key].StockQuantity -= group.Sum(x => x.Quantity);
            }

            receipt.Status = ReceiptStatuses.Completed;
            receipt.ExportDate = DateTime.Now;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Đã duyệt phiếu xuất {receipt.ReceiptCode} và trừ tồn kho thành công.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Lỗi khi duyệt phiếu xuất: {ex.Message}");
        }
    }

    // Từ chối phiếu xuất Pending (Staff/Admin): chuyển trạng thái Cancelled và ghi lý do
    public async Task<(bool Success, string Message)> RejectExportAsync(int exportId, string? reason)
    {
        var receipt = await _context.ExportReceipts.FirstOrDefaultAsync(r => r.ExportID == exportId);
        if (receipt == null)
        {
            return (false, "Không tìm thấy phiếu xuất kho.");
        }

        if (receipt.Status != ReceiptStatuses.Pending)
        {
            return (false, "Chỉ có thể từ chối phiếu xuất đang ở trạng thái Chờ duyệt.");
        }

        receipt.Status = ReceiptStatuses.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            string rejectNote = $"[Từ chối: {reason.Trim()}]";
            receipt.Note = string.IsNullOrWhiteSpace(receipt.Note) ? rejectNote : $"{receipt.Note} {rejectNote}";
        }

        await _context.SaveChangesAsync();
        return (true, $"Đã từ chối yêu cầu xuất kho {receipt.ReceiptCode}.");
    }

    // Hủy phiếu xuất (Admin): nếu phiếu đã hoàn tất thì hoàn trả số lượng về tồn kho
    public async Task<(bool Success, string Message)> CancelExportAsync(int exportId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var receipt = await _context.ExportReceipts
                .Include(r => r.ExportDetails)
                .FirstOrDefaultAsync(r => r.ExportID == exportId);

            if (receipt == null)
            {
                await transaction.RollbackAsync();
                return (false, "Không tìm thấy phiếu xuất kho.");
            }

            if (receipt.Status == ReceiptStatuses.Cancelled)
            {
                await transaction.RollbackAsync();
                return (false, "Phiếu xuất này đã được hủy trước đó.");
            }

            if (receipt.Status == ReceiptStatuses.Completed)
            {
                var productIds = receipt.ExportDetails.Select(d => d.ProductID).Distinct().ToList();
                var products = await _context.Products
                    .Where(p => productIds.Contains(p.ProductID))
                    .ToDictionaryAsync(p => p.ProductID);

                foreach (var group in receipt.ExportDetails.GroupBy(d => d.ProductID))
                {
                    products[group.Key].StockQuantity += group.Sum(x => x.Quantity);
                }
            }

            receipt.Status = ReceiptStatuses.Cancelled;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Đã hủy phiếu xuất {receipt.ReceiptCode}.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Lỗi khi hủy phiếu xuất: {ex.Message}");
        }
    }

    // Kiểm kê / điều chỉnh tồn kho thực tế (Staff/Admin) trong Transaction Serializable
    public async Task<(bool Success, string Message)> AdjustStockAsync(AdjustStockViewModel model, int userId)
    {
        if (model.NewQuantity < 0)
        {
            return (false, "Số lượng thực tế không được âm.");
        }

        if (string.IsNullOrWhiteSpace(model.Reason))
        {
            return (false, "Vui lòng nhập lý do kiểm kê / điều chỉnh.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductID == model.ProductID);
            if (product == null)
            {
                await transaction.RollbackAsync();
                return (false, "Không tìm thấy hàng hóa.");
            }

            if (product.StockQuantity == model.NewQuantity)
            {
                await transaction.RollbackAsync();
                return (false, $"Số lượng kiểm kê của '{product.ProductName}' trùng với tồn kho hiện tại ({product.StockQuantity}).");
            }

            var adjustment = new StockAdjustment
            {
                ProductID = product.ProductID,
                OldQuantity = product.StockQuantity,
                NewQuantity = model.NewQuantity,
                Difference = model.NewQuantity - product.StockQuantity,
                Reason = model.Reason.Trim(),
                AdjustedBy = userId,
                AdjustedAt = DateTime.Now
            };

            product.StockQuantity = model.NewQuantity;
            _context.StockAdjustments.Add(adjustment);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, $"Đã điều chỉnh tồn kho '{product.ProductName}' từ {adjustment.OldQuantity} thành {adjustment.NewQuantity} {product.Unit}.");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return (false, $"Lỗi khi kiểm kê tồn kho: {ex.Message}");
        }
    }

    // Sinh mã phiếu tuần tự theo tiền tố (VD: PN-001, PX-001)
    private async Task<string> GenerateNextCodeAsync(string prefix, bool isImport)
    {
        List<string> existingCodes = isImport
            ? await _context.ImportReceipts.Select(r => r.ReceiptCode).ToListAsync()
            : await _context.ExportReceipts.Select(r => r.ReceiptCode).ToListAsync();

        int maxNumber = 0;
        foreach (string code in existingCodes)
        {
            if (code.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(code.Substring(prefix.Length), out int num) &&
                num > maxNumber)
            {
                maxNumber = num;
            }
        }

        return $"{prefix}{(maxNumber + 1):D3}";
    }
}
