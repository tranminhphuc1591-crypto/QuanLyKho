using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.Services;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Controllers;

// Chỉ Admin và Nhân viên kho (Staff) mới được kiểm kê và điều chỉnh tồn kho
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Staff}")]
public class StockAdjustmentsController : Controller
{
    private readonly AppDbContext _context;
    private readonly InventoryService _inventoryService;

    public StockAdjustmentsController(AppDbContext context, InventoryService inventoryService)
    {
        _context = context;
        _inventoryService = inventoryService;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        const int pageSize = 10;
        var query = _context.StockAdjustments
            .Include(a => a.Product)
            .Include(a => a.Adjuster)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string kw = search.Trim().ToLower();
            query = query.Where(a =>
                (a.Product != null && (a.Product.SKU.ToLower().Contains(kw) || a.Product.ProductName.ToLower().Contains(kw))) ||
                a.Reason.ToLower().Contains(kw));
        }

        int totalItems = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        ViewBag.Search = search;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;

        var list = await query
            .OrderByDescending(a => a.AdjustedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? productId)
    {
        ViewBag.Products = await _context.Products.OrderBy(p => p.SKU).ToListAsync();
        var model = new AdjustStockViewModel();
        if (productId.HasValue)
        {
            var prod = await _context.Products.FindAsync(productId.Value);
            if (prod != null)
            {
                model.ProductID = prod.ProductID;
                model.NewQuantity = prod.StockQuantity;
            }
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdjustStockViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Products = await _context.Products.OrderBy(p => p.SKU).ToListAsync();
            return View(model);
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return RedirectToAction("Login", "Account");
        }

        var result = await _inventoryService.AdjustStockAsync(model, userId);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            ViewBag.Products = await _context.Products.OrderBy(p => p.SKU).ToListAsync();
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
