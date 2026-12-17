using System.ComponentModel.DataAnnotations;

namespace QuanLyKho.ViewModels;

public class ReceiptItemInputViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn hàng hóa.")]
    public int ProductID { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0.")]
    public int Quantity { get; set; } = 1;

    [Range(0, double.MaxValue, ErrorMessage = "Đơn giá không hợp lệ.")]
    public decimal UnitPrice { get; set; }
}

public class CreateImportReceiptViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp.")]
    public int SupplierID { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public List<ReceiptItemInputViewModel> Items { get; set; } = new() { new ReceiptItemInputViewModel() };
}

public class CreateExportReceiptViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [StringLength(150)]
    public string ReceiverName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại người nhận.")]
    [RegularExpression(@"^(0|\+84)[0-9]{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ (VD: 0901234567).")]
    [StringLength(20)]
    public string ReceiverPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng.")]
    [StringLength(255)]
    public string ReceiverAddress { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Note { get; set; }

    public List<ReceiptItemInputViewModel> Items { get; set; } = new() { new ReceiptItemInputViewModel() };
}
