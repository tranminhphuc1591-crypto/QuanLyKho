using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly AppDbContext _context;

    public ProductsController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, int? categoryId, bool lowStockOnly = false, int page = 1)
    {
        const int pageSize = 10;
        var query = _context.Products.Include(p => p.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string kw = search.Trim().ToLower();
            query = query.Where(p => p.SKU.ToLower().Contains(kw) || p.ProductName.ToLower().Contains(kw));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryID == categoryId.Value);
        }

        if (lowStockOnly)
        {
            query = query.Where(p => p.StockQuantity <= p.MinStockLevel);
        }

        int totalItems = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewBag.Search = search;
        ViewBag.CategoryID = categoryId;
        ViewBag.LowStockOnly = lowStockOnly;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.Categories = new SelectList(await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(), "CategoryID", "CategoryName", categoryId);

        var products = await query
            .OrderBy(p => p.SKU)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return View(products);
    }

    // Thẻ kho: xem chi tiết sản phẩm và toàn bộ lịch sử nhập, xuất, kiểm kê
    public async Task<IActionResult> Details(int id)
    {
        var product = await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.ProductID == id);

        if (product == null)
        {
            return NotFound();
        }

        bool isUser = User.IsInRole(UserRoles.User);
        var history = new List<StockHistoryItemViewModel>();

        var imports = await _context.ImportDetails
            .Include(d => d.ImportReceipt)!.ThenInclude(r => r!.Supplier)
            .Include(d => d.ImportReceipt)!.ThenInclude(r => r!.Creator)
            .Where(d => d.ProductID == id && d.ImportReceipt != null)
            .ToListAsync();

        foreach (var d in imports)
        {
            var r = d.ImportReceipt!;
            history.Add(new StockHistoryItemViewModel
            {
                Date = r.ImportDate,
                Type = "Nhập kho",
                ReferenceCode = r.ReceiptCode,
                ReferenceId = isUser ? null : r.ImportID,
                ReferenceController = isUser ? null : "Imports",
                PartnerOrReason = isUser ? "Nhập bổ sung kho" : (r.Supplier?.SupplierName ?? ""),
                QuantityChange = d.Quantity,
                Status = r.Status,
                ActorName = r.Creator?.FullName ?? ""
            });
        }

        var exports = await _context.ExportDetails
            .Include(d => d.ExportReceipt)!.ThenInclude(r => r!.Creator)
            .Where(d => d.ProductID == id && d.ExportReceipt != null)
            .ToListAsync();

        foreach (var d in exports)
        {
            var r = d.ExportReceipt!;
            history.Add(new StockHistoryItemViewModel
            {
                Date = r.ExportDate,
                Type = "Xuất kho",
                ReferenceCode = r.ReceiptCode,
                ReferenceId = isUser ? null : r.ExportID,
                ReferenceController = isUser ? null : "Exports",
                PartnerOrReason = isUser ? "Xuất kho" : r.ReceiverName,
                QuantityChange = -d.Quantity,
                Status = r.Status,
                ActorName = r.Creator?.FullName ?? ""
            });
        }

        var adjustments = await _context.StockAdjustments
            .Include(a => a.Adjuster)
            .Where(a => a.ProductID == id)
            .ToListAsync();

        foreach (var a in adjustments)
        {
            history.Add(new StockHistoryItemViewModel
            {
                Date = a.AdjustedAt,
                Type = "Kiểm kê",
                ReferenceCode = $"KK-{a.AdjustmentID:D3}",
                PartnerOrReason = a.Reason,
                QuantityChange = a.Difference,
                Status = "Đã điều chỉnh",
                ActorName = a.Adjuster?.FullName ?? ""
            });
        }

        var vm = new ProductStockCardViewModel
        {
            Product = product,
            History = history.OrderByDescending(h => h.Date).ToList()
        };

        return View(vm);
    }

    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Create()
    {
        await PopulateCategoriesAsync();
        return View(new Product());
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product model)
    {
        model.SKU = model.SKU.Trim().ToUpperInvariant();

        if (await _context.Products.AnyAsync(p => p.SKU == model.SKU))
        {
            ModelState.AddModelError(nameof(model.SKU), $"Mã SKU '{model.SKU}' đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model.CategoryID);
            return View(model);
        }

        _context.Products.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm hàng hóa '{model.ProductName}' ({model.SKU}).";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            return NotFound();
        }
        await PopulateCategoriesAsync(product.CategoryID);
        return View(product);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product model)
    {
        if (id != model.ProductID)
        {
            return NotFound();
        }

        model.SKU = model.SKU.Trim().ToUpperInvariant();
        if (await _context.Products.AnyAsync(p => p.SKU == model.SKU && p.ProductID != id))
        {
            ModelState.AddModelError(nameof(model.SKU), $"Mã SKU '{model.SKU}' đã được sử dụng cho sản phẩm khác.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model.CategoryID);
            return View(model);
        }

        var existing = await _context.Products.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        // Giữ nguyên StockQuantity để đảm bảo tồn kho chỉ thay đổi qua Transaction Nhập/Xuất
        existing.SKU = model.SKU;
        existing.ProductName = model.ProductName;
        existing.CategoryID = model.CategoryID;
        existing.Unit = model.Unit;
        existing.ImportPrice = model.ImportPrice;
        existing.ExportPrice = model.ExportPrice;
        existing.MinStockLevel = model.MinStockLevel;

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật hàng hóa '{model.ProductName}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null)
        {
            TempData["Error"] = "Không tìm thấy hàng hóa.";
            return RedirectToAction(nameof(Index));
        }

        bool hasTransactions = await _context.ImportDetails.AnyAsync(d => d.ProductID == id)
                            || await _context.ExportDetails.AnyAsync(d => d.ProductID == id);
        if (hasTransactions)
        {
            TempData["Error"] = $"Không thể xóa hàng hóa '{product.ProductName}' vì đã phát sinh phiếu nhập/xuất kho.";
            return RedirectToAction(nameof(Index));
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa hàng hóa '{product.ProductName}'.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync(int? selectedId = null)
    {
        var categories = await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync();
        ViewBag.Categories = new SelectList(categories, "CategoryID", "CategoryName", selectedId);
    }
}
