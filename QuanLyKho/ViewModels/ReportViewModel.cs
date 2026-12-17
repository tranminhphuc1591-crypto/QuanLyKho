namespace QuanLyKho.ViewModels;

public class InventoryReportRowViewModel
{
    public int ProductID { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public int OpeningStock { get; set; }
    public int TotalImported { get; set; }
    public decimal TotalImportAmount { get; set; }
    public int TotalExported { get; set; }
    public decimal TotalExportAmount { get; set; }
    public int EndingStock { get; set; }
    public int CurrentStock { get; set; }
    public int MinStockLevel { get; set; }
}

public class InventoryReportFilterViewModel
{
    public DateTime FromDate { get; set; } = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
    public DateTime ToDate { get; set; } = DateTime.Now.Date;
    public int? CategoryID { get; set; }
    public List<InventoryReportRowViewModel> Rows { get; set; } = new();
}
