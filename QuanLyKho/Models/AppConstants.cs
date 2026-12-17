namespace QuanLyKho.Models;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string User = "User";

    public static readonly string[] All = [Admin, Staff, User];

    public static string ToDisplayName(string? role) => role switch
    {
        Admin => "Quản trị viên",
        Staff => "Nhân viên kho",
        User => "Người dùng",
        _ => role ?? ""
    };
}

public static class ReceiptStatuses
{
    public const string Pending = "Pending";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}
