using System.ComponentModel.DataAnnotations;

namespace QuanLyKho.Models;

public class Category
{
    [Key]
    public int CategoryID { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên loại hàng.")]
    [StringLength(100)]
    public string CategoryName { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
