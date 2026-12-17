using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyKho.Models;

public class Product
{
    [Key]
    public int ProductID { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã SKU.")]
    [StringLength(50)]
    public string SKU { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên hàng hóa.")]
    [StringLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại hàng.")]
    public int CategoryID { get; set; }

    [ForeignKey(nameof(CategoryID))]
    public Category? Category { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập đơn vị tính.")]
    [StringLength(30)]
    public string Unit { get; set; } = "Cái";

    [Range(0, double.MaxValue, ErrorMessage = "Giá nhập phải lớn hơn hoặc bằng 0.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ImportPrice { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Giá xuất phải lớn hơn hoặc bằng 0.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ExportPrice { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn không được âm.")]
    public int StockQuantity { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Mức tồn tối thiểu không được âm.")]
    public int MinStockLevel { get; set; } = 10;

    public ICollection<ImportDetail> ImportDetails { get; set; } = new List<ImportDetail>();
    public ICollection<ExportDetail> ExportDetails { get; set; } = new List<ExportDetail>();
}
