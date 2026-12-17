using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyKho.Models;
using QuanLyKho.Services;

namespace QuanLyKho.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ReportService _reportService;

    public HomeController(ReportService reportService)
    {
        _reportService = reportService;
    }

    // Phân tách Bảng điều khiển theo 3 vai trò: User, Staff, và Admin
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(UserRoles.User) && int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            var userModel = await _reportService.GetUserDashboardDataAsync(userId);
            return View("UserDashboard", userModel);
        }

        if (User.IsInRole(UserRoles.Staff))
        {
            var staffModel = await _reportService.GetStaffDashboardDataAsync();
            return View("StaffDashboard", staffModel);
        }

        var model = await _reportService.GetDashboardDataAsync();
        return View(model);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
