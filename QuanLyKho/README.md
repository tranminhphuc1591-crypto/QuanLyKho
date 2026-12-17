# QuanLyKho — Hệ thống Quản lý Kho và Nhập Xuất Hàng hóa

Ứng dụng Web quản lý kho dành cho doanh nghiệp nhỏ, xây dựng bằng **ASP.NET Core MVC (.NET 9)** kết hợp **MySQL** (`Pomelo.EntityFrameworkCore.MySql`), áp dụng kiến trúc **MVC + 3-Tier** (`Controllers` → `Services` → `Data/Models`).

---

## 1. Cấu trúc giải pháp & Thư mục

- **`QuanLyKho/`** (Ứng dụng Web chính):
  - `Models/`: 9 Entity ánh xạ 9 bảng CSDL (`Users`, `Categories`, `Suppliers`, `Products`, `ImportReceipts`, `ImportDetails`, `ExportReceipts`, `ExportDetails`, `StockAdjustments`).
  - `Data/`: `AppDbContext.cs` và `DbInitializer.cs` (tự động migrate và nạp dữ liệu mẫu khi database trống).
  - `ViewModels/`: ViewModel cho Đăng nhập/Đăng ký/Đổi mật khẩu, Bảng điều khiển 3 vai trò, Phiếu Nhập/Xuất nhiều dòng, Thẻ kho, Kiểm kê kho, Báo cáo, Tài khoản.
  - `Services/`:
    - `PasswordHasherService`: Băm và xác thực mật khẩu bằng **PBKDF2-SHA256** (100.000 vòng + salt 16 byte).
    - `InventoryService`: Xử lý lập/hủy phiếu nhập, lập/duyệt/từ chối/hủy phiếu xuất và kiểm kê điều chỉnh tồn kho trong **Database Transaction (`IsolationLevel.Serializable`)**, chống xuất âm kho.
    - `ReportService`: Tổng hợp Bảng điều khiển riêng cho 3 vai trò, Báo cáo Nhập–Xuất–Tồn (Tồn đầu kỳ / Nhập / Xuất / Tồn cuối kỳ) và xuất CSV chuẩn **UTF-8 BOM**.
  - `Controllers/` & `Views/`: 10 Controllers (`Account`, `Home`, `Categories`, `Suppliers`, `Products`, `Imports`, `Exports`, `StockAdjustments`, `Reports`, `Users`) với giao diện Bootstrap 5, Bootstrap Icons, Chart.js, hỗ trợ **In phiếu** và **Phân trang**.
- **`QuanLyKho.Tests/`** (Project kiểm thử tự động `xUnit` + SQLite in-memory).

---

## 2. Phân quyền & Chức năng theo 3 vai trò

| Vai trò | Bảng điều khiển riêng | Quyền hạn chính |
| :--- | :--- | :--- |
| **Quản trị viên (`Admin`)** | Tổng số mặt hàng, Tổng tồn & Vốn kho, Hàng sắp hết, Giá trị Nhập/Xuất tháng, Biểu đồ VNĐ | Toàn quyền: Quản lý tài khoản, Danh mục, Nhà cung cấp, Hàng hóa (khóa sửa tay tồn kho), Nhập/Xuất/Duyệt/Từ chối/Hủy phiếu, Kiểm kê kho, Thẻ kho, Báo cáo & Xuất CSV |
| **Nhân viên kho (`Staff`)** | Phiếu xuất chờ duyệt (nút Xem & Duyệt nhanh), Hàng sắp hết, Số phiếu Nhập/Xuất tháng | Xem Loại hàng/NCC/Hàng hóa, Lập phiếu nhập, Lập/Duyệt/Từ chối phiếu xuất (kèm lý do), Kiểm kê kho, Thẻ kho, Xem Báo cáo |
| **Người dùng (`User`)** | Mặt hàng có sẵn trong kho, Thống kê & Danh sách yêu cầu của chính mình | Tra cứu Hàng hóa (ẩn Giá nhập), Xem Thẻ kho, Tạo yêu cầu xuất kho (`Pending`, bắt buộc SĐT & Địa chỉ), tự đăng ký tài khoản tại `/Account/Register` (trạng thái chờ Admin phê duyệt kích hoạt `IsActive = false`) |

---

## 3. Cấu hình MySQL & Chạy ứng dụng

### Bước 1: Bật MySQL và cấu hình chuỗi kết nối
Bật **MySQL** (XAMPP hoặc MySQL Server cổng `3306`), kiểm tra file `QuanLyKho/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=quanlykho_db;Uid=root;Pwd=;"
}
```

### Bước 2: Chạy ứng dụng
Ứng dụng tự động chạy `MigrateAsync()` để tạo database `quanlykho_db` (9 bảng) và nạp dữ liệu mẫu khi bảng `Users` còn trống:

```bash
cd QuanLyKho
dotnet restore
dotnet build
dotnet run --urls "http://localhost:5050"
```

> **Mẹo chạy 3 tài khoản cùng lúc trên 1 trình duyệt:** Hệ thống tự động tách tên Cookie xác thực & Antiforgery theo từng cổng (`QuanLyKho.Auth.<cổng>`), nên bạn có thể mở 3 terminal chạy đồng thời `5050` (Admin), `5051` (Staff), `5052` (User) trên 3 tab thường mà không bị đè phiên đăng nhập.

### Bước 3: Chạy kiểm thử tự động (`xUnit`)
```bash
cd QuanLyKho.Tests
dotnet test
```

---

## 4. Tài khoản mẫu (Seed Data)

| Vai trò | Tên đăng nhập | Mật khẩu |
| :--- | :--- | :--- |
| **Quản trị viên (`Admin`)** | `admin` | `Admin@123` |
| **Nhân viên kho (`Staff`)** | `staff` | `Staff@123` |
| **Người dùng (`User`)** | `user` | `User@123` |

---

## 5. Bảng Test Case kiểm thử

| STT | Nhóm | Kịch bản kiểm thử | Kết quả mong đợi |
| :--- | :--- | :--- | :--- |
| **TC01** | Đăng nhập | Đăng nhập với `admin` / `Admin@123` | Đăng nhập thành công, chuyển tới Bảng điều khiển Admin, hiển thị đúng tên và vai trò. |
| **TC02** | Đăng nhập | Đăng nhập sai mật khẩu hoặc tài khoản bị khóa (`IsActive = false`) | Từ chối đăng nhập, hiển thị thông báo lỗi tiếng Việt rõ ràng. |
| **TC03** | Đăng ký | Người dùng tự đăng ký tài khoản mới tại `/Account/Register` | Lưu thành công với vai trò cố định `User` và trạng thái chờ duyệt (`IsActive = false`); chỉ đăng nhập được sau khi `Admin` kích hoạt tài khoản. |
| **TC04** | Phân quyền | `User` truy cập `/Users`, `/Imports`, `/Suppliers`, `/Reports`, `/StockAdjustments` | Bị chặn và chuyển hướng sang `/Account/AccessDenied`; trên Sidebar ẩn toàn bộ mục này và ẩn cột *Giá nhập* ở trang Hàng hóa. |
| **TC05** | CRUD & Ràng buộc | Admin thêm sản phẩm mới; thử xóa sản phẩm/loại hàng/NCC đã phát sinh phiếu | Thêm thành công; khi xóa dữ liệu đã phát sinh giao dịch thì bị chặn và báo lỗi rõ ràng. |
| **TC06** | Khóa tồn kho | Admin mở form *Sửa hàng hóa* (`/Products/Edit`) | Ô *Tồn kho* ở chế độ chỉ đọc (`readonly`), không cho sửa tay trực tiếp. |
| **TC07** | Tìm kiếm & Phân trang | Tìm sản phẩm theo SKU/tên, lọc "Hàng sắp hết", chuyển trang ở danh sách | Lọc chính xác; phân trang 10 dòng/trang hoạt động mượt mà. |
| **TC08** | Nhập kho | `Staff`/`Admin` lập phiếu nhập nhiều dòng tại `/Imports/Create` | Tự sinh mã `PN-xxx`, tự tính tổng tiền, cộng đúng `StockQuantity` trong Transaction. |
| **TC09** | Hủy phiếu nhập | `Admin` bấm "Hủy phiếu nhập" với phiếu đã hoàn tất | Trừ lại `StockQuantity` trong Transaction; nếu tồn kho hiện tại không đủ trừ thì rollback và báo lỗi. |
| **TC10** | Yêu cầu xuất (`User`) | `User` tạo yêu cầu xuất kho nhập đủ SĐT (đúng định dạng) & Địa chỉ | Tạo phiếu `PX-xxx` ở trạng thái `Pending`, chưa trừ `StockQuantity`. |
| **TC11** | Duyệt & Từ chối (`Staff`) | `Staff` duyệt phiếu `Pending` đủ tồn hoặc bấm *Từ chối* kèm lý do | Duyệt → trừ tồn kho & sang `Completed`; Từ chối → sang `Cancelled` kèm lý do lưu trong ghi chú. |
| **TC12** | Chống xuất âm kho | Lập/duyệt phiếu xuất có số lượng > `StockQuantity` | Transaction `Serializable` rollback hoàn toàn, báo lỗi tên sản phẩm thiếu hàng, tồn kho giữ nguyên. |
| **TC13** | Kiểm kê & Thẻ kho | `Staff`/`Admin` lập phiếu kiểm kê tại `/StockAdjustments/Create` và xem `/Products/Details` | Cập nhật tồn kho theo thực tế, lưu lịch sử chênh lệch và hiển thị đầy đủ trên Thẻ kho của sản phẩm. |
| **TC14** | Báo cáo, In & CSV | Xem Báo cáo Nhập–Xuất–Tồn theo ngày, bấm *Xuất CSV* (Admin) và *In phiếu* | Tồn đầu kỳ + Nhập - Xuất = Tồn cuối kỳ chính xác; tải CSV chuẩn UTF-8 BOM không lỗi font Excel; in phiếu ẩn menu và có chữ ký. |
| **TC15** | Tranh chấp đồng thời | Hai `Staff` cùng lúc duyệt 2 phiếu xuất `Pending` cùng một sản phẩm khiến tổng vượt tồn kho | Transaction mức `Serializable` thực hiện Rollback giao dịch vi phạm, không trừ kho và không để tồn âm. |
| **TC16** | Ngoại lệ hủy phiếu nhập | `Admin` hủy phiếu nhập nhưng lượng tồn kho hiện tại nhỏ hơn số lượng trên phiếu nhập | Rollback hoàn toàn, giữ nguyên tồn kho và hiển thị thông báo không đủ tồn để hoàn trả. |
| **TC17** | Bảo vệ tài khoản Admin | `Admin` thử tự khóa (`IsActive = false`) tài khoản của chính mình tại `/Users/Edit` | Hệ thống chặn thao tác tự khóa, giữ nguyên trạng thái hoạt động và báo lỗi rõ ràng. |
