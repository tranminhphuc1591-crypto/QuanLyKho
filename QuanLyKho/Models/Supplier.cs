using System.ComponentModel.DataAnnotations;

namespace QuanLyKho.Models;

public class Supplier
{
    [Key]
    public int SupplierID { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên nhà cung cấp.")]
    [StringLength(150)]
    public string SupplierName { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(100)]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string? Email { get; set; }

    [StringLength(255)]
    public string? Address { get; set; }

    public ICollection<ImportReceipt> ImportReceipts { get; set; } = new List<ImportReceipt>();
}
