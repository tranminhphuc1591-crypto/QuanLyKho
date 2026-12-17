using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.Services;
using QuanLyKho.ViewModels;

namespace QuanLyKho.Controllers;

// Quản lý tài khoản và phân quyền (chỉ Admin)
[Authorize(Roles = UserRoles.Admin)]
public class UsersController : Controller
{
    private readonly AppDbContext _context;
    private readonly PasswordHasherService _passwordHasher;

    public UsersController(AppDbContext context, PasswordHasherService passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _context.Users.OrderBy(u => u.UserID).ToListAsync();
        return View(users);
    }

    public IActionResult Create()
    {
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        model.Username = model.Username.Trim();

        if (!UserRoles.All.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Vai trò không hợp lệ.");
        }

        if (await _context.Users.AnyAsync(u => u.Username == model.Username))
        {
            ModelState.AddModelError(nameof(model.Username), $"Tên đăng nhập '{model.Username}' đã tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new User
        {
            Username = model.Username,
            PasswordHash = _passwordHasher.HashPassword(model.Password),
            FullName = model.FullName.Trim(),
            Role = model.Role,
            IsActive = model.IsActive,
            CreatedAt = DateTime.Now
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Đã tạo tài khoản '{user.Username}'.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        var model = new EditUserViewModel
        {
            UserID = user.UserID,
            Username = user.Username,
            FullName = user.FullName,
            Role = user.Role,
            IsActive = user.IsActive
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EditUserViewModel model)
    {
        if (id != model.UserID)
        {
            return NotFound();
        }

        if (!UserRoles.All.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Vai trò không hợp lệ.");
        }

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int currentUserId) &&
            currentUserId == id && !model.IsActive)
        {
            ModelState.AddModelError(nameof(model.IsActive), "Không thể tự khóa tài khoản đang đăng nhập.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        user.FullName = model.FullName.Trim();
        user.Role = model.Role;
        user.IsActive = model.IsActive;

        if (!string.IsNullOrWhiteSpace(model.NewPassword))
        {
            user.PasswordHash = _passwordHasher.HashPassword(model.NewPassword);
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Đã cập nhật tài khoản '{user.Username}'.";
        return RedirectToAction(nameof(Index));
    }

    // Khóa / Mở khóa tài khoản (chặn Admin tự khóa chính mình)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int currentUserId) &&
            currentUserId == id)
        {
            TempData["Error"] = "Không thể tự khóa tài khoản của chính mình.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _context.Users.FindAsync(id);
        if (user == null)
        {
            TempData["Error"] = "Không tìm thấy tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        await _context.SaveChangesAsync();

        string state = user.IsActive ? "kích hoạt" : "khóa";
        TempData["Success"] = $"Đã {state} tài khoản '{user.Username}'.";
        return RedirectToAction(nameof(Index));
    }
}
