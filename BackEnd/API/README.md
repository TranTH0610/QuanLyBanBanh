# BackEnd API LÒ VI SÓNG

Đã triển khai kết nối SQL Server và API đăng nhập UC-01 dùng chung cho bốn vai trò. Web và Windows Forms đã nối API đăng nhập; Web đã nối đăng ký UC-02, hồ sơ UC-03, xem bánh UC-04, tìm/lọc UC-05 và giỏ thật UC-07. [UC-05](../../Docs/TimKiemBanh.md) dùng GET /api/banh/tim-kiem với tuKhoa và maDanhMuc. Xem [Docs/GioHang.md](../../Docs/GioHang.md) cho API giỏ theo chủ phiên. Xem Docs/XemBanh.md cho API công khai chỉ đọc. Chi tiết file, cấu hình phiên, hợp đồng API và kiểm tra đăng nhập nằm trong [Docs/DangNhap.md](../../Docs/DangNhap.md).

## Vị trí các file

```text
BackEnd/
├── API/
│   ├── LoViSong.API.csproj
│   ├── Program.cs
│   ├── Configuration/
│   │   └── DatabaseServiceRegistration.cs
│   ├── HealthChecks/
│   │   └── DatabaseHealthCheck.cs
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   ├── appsettings.Local.example.json
│   └── appsettings.Local.json          Cấu hình riêng, Git bỏ qua
└── DAL/
    ├── LoViSong.DAL.csproj
    └── SqlConnectionFactory.cs
```

- `Program`: khởi động API và ánh xạ đường dẫn.
- `DatabaseServiceRegistration`: đọc cấu hình và đăng ký dịch vụ kết nối.
- `SqlConnectionFactory`: tạo kết nối SQL chưa mở để các thành phần DAL dùng chung; bên gọi mở và giải phóng kết nối.
- `DatabaseHealthCheck`: mở kết nối đến database đã cấu hình và chạy `SELECT 1`. Không sửa schema, không đọc hoặc ghi dữ liệu nghiệp vụ.

API tham chiếu DAL, BLL và Contracts; DAL và BLL dùng chung Domain. Các project nằm trong nhóm BackEnd của `QuanLyBanBanh.sln`. Phần cây thư mục bên trên mô tả kết nối database; các file đăng nhập được liệt kê trong tài liệu UC-01.

## Cấu hình kết nối cục bộ

Máy hiện tại đã có `appsettings.Local.json` được tạo bằng mật khẩu SQL Server hiện có trong `.env`. Không đưa file này hoặc `.env` lên Git. File cấu hình cục bộ cũng được loại khỏi kết quả publish của API.

Trên máy mới:

1. Sao chép `appsettings.Local.example.json` thành `appsettings.Local.json` trong cùng thư mục API.
2. Thay `YOUR_SQL_PASSWORD` bằng mật khẩu SQL Server trên máy đó. Khi mật khẩu có dấu phân cách chuỗi kết nối, cần đặt giá trị theo cú pháp connection string hợp lệ.
3. Giữ Server `127.0.0.1,14330` và Database `QuanLyBanBanh` khi API chạy trên Windows, SQL Server chạy trong Docker Compose hiện tại.
4. Tạo khóa ký ngẫu nhiên và điền vào `DangNhap:KhoaKy` theo [hướng dẫn đăng nhập](../../Docs/DangNhap.md#cau-hinh-phien). API yêu cầu khóa này ngay khi khởi động.

API đọc cấu hình bằng khóa `ConnectionStrings:QuanLyBanBanh`. Có thể dùng biến môi trường `ConnectionStrings__QuanLyBanBanh` để ghi đè file cục bộ. API không tự đọc `.env`; nếu đổi mật khẩu SQL Server thì phải cập nhật cấu hình kết nối tương ứng.

`Encrypt=True;TrustServerCertificate=True` dùng cho kết nối phát triển cục bộ với SQL Server container hiện tại. Không in connection string hoặc mật khẩu trong log, tài liệu hay phản hồi API.

## Chạy API

Mở Docker Desktop, bảo đảm dịch vụ `sqlserver` của dự án đang chạy. Tại thư mục gốc:

```powershell
docker compose up -d sqlserver
dotnet run --project BackEnd/API/LoViSong.API.csproj
```

Trong Visual Studio, chọn `LoViSong.API` làm Startup Project và chạy profile cùng tên. Cổng phát triển trong `Properties/launchSettings.json` là 5080, chỉ trên localhost.

Mở http://localhost:5080/health/database hoặc kiểm tra bằng PowerShell:

```powershell
Invoke-WebRequest http://localhost:5080/health/database |
    Select-Object StatusCode, Content
```

- HTTP 200 và `Healthy`: API mở được kết nối và chạy truy vấn thành công.
- HTTP 503 và `Unhealthy`: chưa kết nối được SQL Server; kiểm tra Docker, database và cấu hình cục bộ. Phản hồi không hiển thị thông tin đăng nhập.
- Nếu chưa có chuỗi kết nối, API dừng khởi động với thông báo yêu cầu cấu hình.

## Kiểm tra đúng phạm vi bước 1

```powershell
dotnet build BackEnd/API/LoViSong.API.csproj
```

Lệnh này chỉ build API và DAL được tham chiếu. Sau đó chạy API và gọi `/health/database` để kiểm tra kết nối thật. Không cần chạy lại giao diện, các UC hoặc bộ kiểm tra schema.

Kết quả xác minh bước 1 ngày 2026-11-29: API và DAL build thành công, 0 lỗi, 0 cảnh báo; gọi `http://localhost:5080/health/database` nhận HTTP 200 với nội dung `Healthy` khi kết nối database `QuanLyBanBanh` trong Docker.

## Thư viện và nguồn đối chiếu

- UC-06 đặt bánh: [Docs/DatBanh.md](../../Docs/DatBanh.md). Khách đăng nhập dùng `GET /api/khach-hang/dat-banh/xem-truoc`, `POST /api/khach-hang/dat-banh`, `GET /api/khach-hang/dat-banh/ket-qua/{maDon}`. Cấu hình `DatBanh:PhiGiaoHang` là 25000 theo quyết định người dùng; API tự tính tổng và không nhận tiền/phí từ Web.
- .NET 8 dùng cùng phiên bản đích với project hiện có trên máy.
- [Microsoft.Data.SqlClient 6.1.7](https://www.nuget.org/packages/Microsoft.Data.SqlClient/6.1.7): thư viện kết nối SQL Server trong DAL.
- [Health checks ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-8.0): cơ chế kiểm tra kết nối của API.
- Schema và quy tắc nghiệp vụ: [Docs/DatabaseSchema.md](../../Docs/DatabaseSchema.md).

- UC-10 đối soát COD đã nối Web nhân viên và Windows Forms Admin: [API, quyền, lớp và kiểm tra](../../Docs/DoiSoatCOD.md). Khởi động lại API để nạp controller mới.
