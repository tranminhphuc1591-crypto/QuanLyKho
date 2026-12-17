using System.ComponentModel.DataAnnotations;
using QuanLyKho.Models;

namespace QuanLyKho.ViewModels;

public class StockHistoryItemViewModel
{
    public DateTime Date { get; set; }
    public string Type { get; set; } = string.Empty; // Nhập kho, Xuất kho, Kiểm kê
    public string ReferenceCode { get; set; } = string.Empty;
    public int? ReferenceId { get; set; }
    public string? ReferenceController { get; set; }
    public string PartnerOrReason { get; set; } = string.Empty;
    public int QuantityChange { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ActorName { get; set; } = string.Empty;
}

public class ProductStockCardViewModel
{
    public Product Product { get; set; } = null!;
    public List<StockHistoryItemViewModel> History { get; set; } = new();
}

public class AdjustStockViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn hàng hóa.")]
    public int ProductID { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng kiểm kê thực tế không được âm.")]
    public int NewQuantity { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập lý do kiểm kê / điều chỉnh.")]
    [StringLength(255)]
    public string Reason { get; set; } = string.Empty;
}
