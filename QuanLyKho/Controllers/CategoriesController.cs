using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;

namespace QuanLyKho.Controllers;

[Authorize]
public class CategoriesController : Controller
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Categories.Include(c => c.Products).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string kw = search.Trim().ToLower();
            query = query.Where(c => c.CategoryName.ToLower().Contains(kw));
        }

        ViewBag.Search = search;
        var list = await query.OrderBy(c => c.CategoryName).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult Create()
    {
        return View(new Category());
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Categories.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm loại hàng '{model.CategoryName}'.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }
        return View(category);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        if (id != model.CategoryID)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật loại hàng '{model.CategoryName}'.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null)
        {
            TempData["Error"] = "Không tìm thấy loại hàng.";
            return RedirectToAction(nameof(Index));
        }

        bool hasProducts = await _context.Products.AnyAsync(p => p.CategoryID == id);
        if (hasProducts)
        {
            TempData["Error"] = $"Không thể xóa loại hàng '{category.CategoryName}' vì đang có hàng hóa thuộc loại này.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa loại hàng '{category.CategoryName}'.";
        return RedirectToAction(nameof(Index));
    }
}
