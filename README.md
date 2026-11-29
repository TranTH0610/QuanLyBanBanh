# LÒ VI SÓNG — Quản lý bán bánh

Hệ thống bán bánh thành phẩm, giao hàng nội bộ và thu tiền COD. Hiện đã có schema SQL Server và bản thiết kế giao diện tương tác Web cùng ứng dụng Windows Forms dùng dữ liệu mẫu.

## Mở giao diện

- **Web khách hàng, nhân viên, người giao hàng:** chạy `FrontEnd/StartPreview.ps1`, mở http://127.0.0.1:4173/Web/.
- **Quản lý Windows Forms:** mở `QuanLyBanBanh.sln`, chạy project `LoViSong.Desktop`; hoặc `dotnet run --project FrontEnd/Desktop/LoViSong.Desktop.csproj`.
- [Hướng dẫn và ảnh giao diện](Docs/GiaoDien/README.md).
- [UC và màn hình tương ứng](Docs/GiaoDien/UseCaseScreenMap.md).
- [Hệ thống thiết kế hồng–trắng](design-system/lo-vi-song/MASTER.md).

Các giao diện dùng dữ liệu minh họa, chưa kết nối API hoặc SQL Server. Windows Forms dùng .NET 8 có sẵn trên máy; Web buildless chưa cố định framework triển khai chính thức.

## Giao diện

- `FrontEnd/Web/KhachHang`: giao diện khách hàng, chia theo nhóm UC.
- `FrontEnd/Web/NhanVien`: giao diện nhân viên cửa hàng.
- `FrontEnd/Web/NguoiGiaoHang`: giao diện người giao hàng.
- `FrontEnd/Web/DungChung`: đăng nhập và các thành phần dùng chung trên Web.
- `FrontEnd/Web/NoiBoDungChung`: tra cứu COD và khách hàng cho nhân viên.
- `FrontEnd/Desktop/Admin`: giao diện quản lý theo nhóm UC.
- `FrontEnd/Desktop/DangNhap`: đăng nhập của ứng dụng desktop.
- `ApiClients` trong mỗi ứng dụng: mã gọi BackEnd API.

Một màn hình có thể đáp ứng nhiều UC. Ví dụ tìm kiếm UC-05 có thể tích hợp vào màn hình danh sách bánh UC-04; không cần sao chép màn hình. UC-06.1 là xử lý nội bộ, không có màn hình riêng.

## BackEnd dùng chung

- `API`: nhận yêu cầu từ Web và Desktop, xác thực và kiểm tra quyền truy cập.
- `Domain`: các lớp trong sơ đồ lớp, giữ thuộc tính và hành vi đã thiết kế.
- `BLL`: điều phối nghiệp vụ, chia theo tác nhân; chức năng chung đặt trong `DungChung` hoặc `NoiBoDungChung`.
- `DAL/Repositories`: truy cập cơ sở dữ liệu, dùng chung cho các UC.
- `Contracts/Requests` và `Contracts/Responses`: cấu trúc dữ liệu gửi và nhận qua API.

Luồng xử lý: Web hoặc Desktop → API → BLL → Domain và DAL → SQL Server.

Các lớp Domain chỉ viết một lần; không tạo bản sao trong mỗi UC hoặc tác nhân. FrontEnd gọi API, không truy cập SQL Server trực tiếp. Quyền phải được kiểm tra tại BackEnd. Các thao tác giữ tồn và tạo đơn phải được lưu nhất quán trong cùng transaction.

## Tài liệu và dữ liệu

- `Database/Scripts`: script tạo bảng, khóa và ràng buộc.
- `Database/SeedData`: script dữ liệu mẫu.
- `Docs/SoDoLop`: sơ đồ lớp.
- `Docs/GiaoDien`: thiết kế màn hình Web và Desktop.
- [Đối chiếu UC](Docs/UseCaseMapping.md).
- [Đặc tả chuẩn cơ sở dữ liệu](Docs/DatabaseSchema.md): đọc trước khi triển khai Domain, DAL, BLL hoặc thay đổi schema.

Solution hiện chứa project giao diện Windows Forms. BackEnd còn là khung thư mục; chưa có project API hoặc kết nối dữ liệu từ ứng dụng. Các file `.gitkeep` giúp Git lưu lại thư mục rỗng; có thể bỏ chúng khi thư mục đã có mã nguồn.

## SQL Server trong Docker

Mở Docker Desktop với Linux containers. Lần đầu, sao chép `.env.example` thành `.env` nếu chưa có file này, rồi đặt mật khẩu riêng đủ mạnh trong `SQL_PASSWORD`. Không đưa `.env` lên Git.

Chạy tại thư mục gốc:

```powershell
docker compose up -d
docker compose ps
docker compose logs --tail 30 sqlserver
```

Kết nối SSMS với Server name `localhost,14330`, SQL Server Authentication, tài khoản `sa`, mật khẩu trong `.env`. Bật Trust server certificate khi phát triển trên máy. Chạy `Database/Scripts/00_CreateDatabase.sql` để tạo database nếu chưa có; script có thể chạy lại.

BackEnd chạy trên máy sử dụng chuỗi kết nối sau, thay phần mật khẩu bằng giá trị trong `.env` và lưu bằng cấu hình cục bộ hoặc User Secrets:

```text
Server=localhost,14330;Database=QuanLyBanBanh;User Id=sa;Password=<SQL_PASSWORD>;Encrypt=True;TrustServerCertificate=True;
```

Nếu BackEnd chạy trong cùng mạng Docker Compose, dùng `Server=sqlserver,1433`.

`docker compose stop` dừng dịch vụ; `docker compose up -d` chạy lại. Dữ liệu nằm trong named volume `sqlserver_data`. Không dùng `docker compose down -v` nếu muốn giữ dữ liệu. Sửa `.env` sau khi SQL Server đã khởi tạo thành công không tự đổi mật khẩu trong database.

Hiện cấu hình Docker chỉ chạy SQL Server. Database đã có schema 17 bảng, 104 cột theo tài liệu và các quyết định đã chốt; chưa có dữ liệu mẫu và chưa có project API để nối chuỗi kết nối. Tạo schema bằng `Database/Scripts/01_CreateSchema.sql`, xác minh bằng `02_VerifySchema.sql` và kiểm tra ràng buộc bằng `03_TestConstraints.sql`. Cách chạy đầy đủ được ghi trong `Docs/DatabaseSchema.md`.
