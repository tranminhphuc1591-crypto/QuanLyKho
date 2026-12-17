using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyKho.Data;
using QuanLyKho.Models;
using QuanLyKho.Services;

namespace QuanLyKho.Controllers;

// Chỉ Admin và Nhân viên kho (Staff) mới được xem Báo cáo Nhập–Xuất–Tồn
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Staff}")]
public class ReportsController : Controller
{
    private readonly AppDbContext _context;
    private readonly ReportService _reportService;

    public ReportsController(AppDbContext context, ReportService reportService)
    {
        _context = context;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? categoryId)
    {
        var start = fromDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        var end = toDate ?? DateTime.Now.Date;

        var report = await _reportService.GetInventoryReportAsync(start, end, categoryId);
        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
            "CategoryID",
            "CategoryName",
            categoryId);

        return View(report);
    }

    // Xuất báo cáo Nhập–Xuất–Tồn ra file CSV chuẩn UTF-8 BOM (chỉ Admin)
    [HttpGet]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<IActionResult> ExportCsv(DateTime? fromDate, DateTime? toDate, int? categoryId)
    {
        var start = fromDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        var end = toDate ?? DateTime.Now.Date;

        var report = await _reportService.GetInventoryReportAsync(start, end, categoryId);
        byte[] csvBytes = _reportService.ExportInventoryCsvBytes(report);
        string fileName = $"BaoCao_NhapXuatTon_{start:yyyyMMdd}_{end:yyyyMMdd}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }
}
