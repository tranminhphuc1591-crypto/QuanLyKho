using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.Services;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Controllers;

// Chỉ Admin và Nhân viên kho (Staff) mới được lập và xem phiếu nhập kho
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Staff}")]
public class ImportsController : Controller
{
    private readonly AppDbContext _context;
    private readonly InventoryService _inventoryService;

    public ImportsController(AppDbContext context, InventoryService inventoryService)
    {
        _context = context;
        _inventoryService = inventoryService;
    }

    public async Task<IActionResult> Index(string? search, string? status, int page = 1)
    {
        const int pageSize = 10;
        var query = _context.ImportReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Creator)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string kw = search.Trim().ToLower();
            query = query.Where(r =>
                r.ReceiptCode.ToLower().Contains(kw) ||
                (r.Supplier != null && r.Supplier.SupplierName.ToLower().Contains(kw)));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(r => r.Status == status);
        }

        int totalItems = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        var receipts = await query
            .OrderByDescending(r => r.ImportDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return View(receipts);
    }

    public async Task<IActionResult> Details(int id)
    {
        var receipt = await _context.ImportReceipts
            .Include(r => r.Supplier)
            .Include(r => r.Creator)
            .Include(r => r.ImportDetails)
                .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(r => r.ImportID == id);

        if (receipt == null)
        {
            return NotFound();
        }

        return View(receipt);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new CreateImportReceiptViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateImportReceiptViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(model);
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return RedirectToAction("Login", "Account");
        }

        var result = await _inventoryService.CreateImportAsync(model, userId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateDropdownsAsync();
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.ImportId });
    }

    // Chỉ Admin mới có quyền hủy phiếu nhập kho
    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _inventoryService.CancelImportAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateDropdownsAsync()
    {
        var suppliers = await _context.Suppliers.OrderBy(s => s.SupplierName).ToListAsync();
        var products = await _context.Products.OrderBy(p => p.SKU).ToListAsync();

        ViewBag.Suppliers = new SelectList(suppliers, "SupplierID", "SupplierName");
        ViewBag.Products = products;
    }
}
