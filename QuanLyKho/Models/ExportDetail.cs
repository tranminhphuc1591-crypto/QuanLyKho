using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyKho.Models;

public class ExportDetail
{
    [Key]
    public int ExportDetailID { get; set; }

    [Required]
    public int ExportID { get; set; }

    [ForeignKey(nameof(ExportID))]
    public ExportReceipt? ExportReceipt { get; set; }

    [Required]
    public int ProductID { get; set; }

    [ForeignKey(nameof(ProductID))]
    public Product? Product { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0.")]
    public int Quantity { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Đơn giá không được âm.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }
}
