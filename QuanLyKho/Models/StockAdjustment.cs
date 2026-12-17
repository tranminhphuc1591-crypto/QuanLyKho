using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyKho.Models;

public class StockAdjustment
{
    [Key]
    public int AdjustmentID { get; set; }

    [Required]
    public int ProductID { get; set; }

    [ForeignKey(nameof(ProductID))]
    public Product? Product { get; set; }

    public int OldQuantity { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng thực tế không được âm.")]
    public int NewQuantity { get; set; }

    public int Difference { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập lý do kiểm kê / điều chỉnh.")]
    [StringLength(255)]
    public string Reason { get; set; } = string.Empty;

    [Required]
    public int AdjustedBy { get; set; }

    [ForeignKey(nameof(AdjustedBy))]
    public User? Adjuster { get; set; }

    public DateTime AdjustedAt { get; set; } = DateTime.Now;
}
