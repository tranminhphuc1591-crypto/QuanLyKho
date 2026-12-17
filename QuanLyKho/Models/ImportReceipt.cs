using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyKho.Models;

public class ImportReceipt
{
    [Key]
    public int ImportID { get; set; }

    [Required]
    [StringLength(20)]
    public string ReceiptCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp.")]
    public int SupplierID { get; set; }

    [ForeignKey(nameof(SupplierID))]
    public Supplier? Supplier { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    [ForeignKey(nameof(CreatedBy))]
    public User? Creator { get; set; }

    public DateTime ImportDate { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = ReceiptStatuses.Completed;

    [StringLength(500)]
    public string? Note { get; set; }

    public ICollection<ImportDetail> ImportDetails { get; set; } = new List<ImportDetail>();
}
