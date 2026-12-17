using Microsoft.EntityFrameworkCore;
using QuanLyKho.Models;

namespace QuanLyKho.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ImportReceipt> ImportReceipts => Set<ImportReceipt>();
    public DbSet<ImportDetail> ImportDetails => Set<ImportDetail>();
    public DbSet<ExportReceipt> ExportReceipts => Set<ExportReceipt>();
    public DbSet<ExportDetail> ExportDetails => Set<ExportDetail>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();

    // Cấu hình tên bảng, chỉ mục duy nhất (Unique) và khóa ngoại (chặn xóa khi đã có dữ liệu liên quan)
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasIndex(u => u.Username).IsUnique();
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("Suppliers");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasIndex(p => p.SKU).IsUnique();
            entity.HasOne(p => p.Category)
                  .WithMany(c => c.Products)
                  .HasForeignKey(p => p.CategoryID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ImportReceipt>(entity =>
        {
            entity.ToTable("ImportReceipts");
            entity.HasIndex(r => r.ReceiptCode).IsUnique();
            entity.HasOne(r => r.Supplier)
                  .WithMany(s => s.ImportReceipts)
                  .HasForeignKey(r => r.SupplierID)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Creator)
                  .WithMany(u => u.ImportReceipts)
                  .HasForeignKey(r => r.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ImportDetail>(entity =>
        {
            entity.ToTable("ImportDetails");
            entity.HasOne(d => d.ImportReceipt)
                  .WithMany(r => r.ImportDetails)
                  .HasForeignKey(d => d.ImportID)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(d => d.Product)
                  .WithMany(p => p.ImportDetails)
                  .HasForeignKey(d => d.ProductID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExportReceipt>(entity =>
        {
            entity.ToTable("ExportReceipts");
            entity.HasIndex(r => r.ReceiptCode).IsUnique();
            entity.HasOne(r => r.Creator)
                  .WithMany(u => u.ExportReceipts)
                  .HasForeignKey(r => r.CreatedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExportDetail>(entity =>
        {
            entity.ToTable("ExportDetails");
            entity.HasOne(d => d.ExportReceipt)
                  .WithMany(r => r.ExportDetails)
                  .HasForeignKey(d => d.ExportID)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(d => d.Product)
                  .WithMany(p => p.ExportDetails)
                  .HasForeignKey(d => d.ProductID)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockAdjustment>(entity =>
        {
            entity.ToTable("StockAdjustments");
            entity.HasOne(a => a.Product)
                  .WithMany()
                  .HasForeignKey(a => a.ProductID)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Adjuster)
                  .WithMany()
                  .HasForeignKey(a => a.AdjustedBy)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
