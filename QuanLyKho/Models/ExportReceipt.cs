using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyKho.Models;

public class ExportReceipt
{
    [Key]
    public int ExportID { get; set; }

    [Required]
    [StringLength(20)]
    public string ReceiptCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [StringLength(150)]
    public string ReceiverName { get; set; } = string.Empty;

    [StringLength(20)]
    public string? ReceiverPhone { get; set; }

    [StringLength(255)]
    public string? ReceiverAddress { get; set; }

    [Required]
    public int CreatedBy { get; set; }

    [ForeignKey(nameof(CreatedBy))]
    public User? Creator { get; set; }

    public DateTime ExportDate { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = ReceiptStatuses.Pending;

    [StringLength(500)]
    public string? Note { get; set; }

    public ICollection<ExportDetail> ExportDetails { get; set; } = new List<ExportDetail>();
}
