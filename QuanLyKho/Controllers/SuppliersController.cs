using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;

namespace QuanLyKho.Controllers;

// Chỉ Admin và Nhân viên kho (Staff) mới được xem Nhà cung cấp; Admin có toàn quyền thêm/sửa/xóa
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Staff}")]
public class SuppliersController : Controller
{
    private readonly AppDbContext _context;

    public SuppliersController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Suppliers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string kw = search.Trim().ToLower();
            query = query.Where(s =>
                s.SupplierName.ToLower().Contains(kw) ||
                (s.Phone != null && s.Phone.Contains(kw)) ||
                (s.Email != null && s.Email.ToLower().Contains(kw)));
        }

        ViewBag.Search = search;
        var list = await query.OrderBy(s => s.SupplierName).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Create()
    {
        return View(new Supplier());
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Supplier model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Suppliers.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm nhà cung cấp '{model.SupplierName}'.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null)
        {
            return NotFound();
        }
        return View(supplier);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Supplier model)
    {
        if (id != model.SupplierID)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật nhà cung cấp '{model.SupplierName}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null)
        {
            TempData["Error"] = "Không tìm thấy nhà cung cấp.";
            return RedirectToAction(nameof(Index));
        }

        bool hasImports = await _context.ImportReceipts.AnyAsync(r => r.SupplierID == id);
        if (hasImports)
        {
            TempData["Error"] = $"Không thể xóa nhà cung cấp '{supplier.SupplierName}' vì đã phát sinh phiếu nhập kho.";
            return RedirectToAction(nameof(Index));
        }

        _context.Suppliers.Remove(supplier);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa nhà cung cấp '{supplier.SupplierName}'.";
        return RedirectToAction(nameof(Index));
    }
}
