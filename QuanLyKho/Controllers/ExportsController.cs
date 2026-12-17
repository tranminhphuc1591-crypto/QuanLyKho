using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.Services;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Controllers;

[Authorize]
public class ExportsController : Controller
{
    private readonly AppDbContext _context;
    private readonly InventoryService _inventoryService;

    public ExportsController(AppDbContext context, InventoryService inventoryService)
    {
        _context = context;
        _inventoryService = inventoryService;
    }

    // Danh sách phiếu xuất: User chỉ xem phiếu của mình; Staff và Admin xem toàn bộ
    public async Task<IActionResult> Index(string? search, string? status, int page = 1)
    {
        const int pageSize = 10;
        var query = _context.ExportReceipts
            .Include(r => r.Creator)
            .AsQueryable();

        if (User.IsInRole(UserRoles.User) && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            query = query.Where(r => r.CreatedBy == userId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string kw = search.Trim().ToLower();
            query = query.Where(r =>
                r.ReceiptCode.ToLower().Contains(kw) ||
                r.ReceiverName.ToLower().Contains(kw));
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
            .OrderByDescending(r => r.ExportDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return View(receipts);
    }

    public async Task<IActionResult> Details(int id)
    {
        var receipt = await _context.ExportReceipts
            .Include(r => r.Creator)
            .Include(r => r.ExportDetails)
                .ThenInclude(d => d.Product)
            .FirstOrDefaultAsync(r => r.ExportID == id);

        if (receipt == null)
        {
            return NotFound();
        }

        if (User.IsInRole(UserRoles.User) &&
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId) &&
            receipt.CreatedBy != userId)
        {
            return Forbid();
        }

        return View(receipt);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateProductsAsync();
        return View(new CreateExportReceiptViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateExportReceiptViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProductsAsync();
            return View(model);
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return RedirectToAction("Login", "Account");
        }

        // User tạo yêu cầu ở trạng thái Pending; Staff/Admin hoàn tất xuất kho ngay
        bool completeImmediately = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Staff);
        var result = await _inventoryService.CreateExportAsync(model, userId, completeImmediately);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateProductsAsync();
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.ExportId });
    }

    // Duyệt yêu cầu xuất kho (chỉ Staff và Admin)
    [HttpPost]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Staff}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _inventoryService.ApproveExportAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Từ chối yêu cầu xuất kho Pending kèm lý do (Staff và Admin)
    [HttpPost]
    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Staff}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var result = await _inventoryService.RejectExportAsync(id, reason);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // Hủy phiếu xuất kho (chỉ Admin)
    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _inventoryService.CancelExportAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateProductsAsync()
    {
        ViewBag.Products = await _context.Products.OrderBy(p => p.SKU).ToListAsync();
    }
}
