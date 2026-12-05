# LÒ VI SÓNG — Quản lý bán bánh

[Hướng dẫn cài đặt hoàn chỉnh trên Windows](Docs/HuongDanCaiDat.md): chuẩn bị công cụ, database, cấu hình API, dữ liệu mẫu, chạy Web/Desktop và xử lý lỗi thường gặp.

Hệ thống bán bánh thành phẩm, giao hàng nội bộ và thu tiền COD. UC-01–UC-13 đã nối API–SQL Server; UC-13 xử lý đơn trên Web nhân viên, UC-10 có Web nhân viên và Windows Forms Admin, UC-11/12 trên Windows Forms. Các nghiệp vụ tiếp theo vẫn là giao diện mẫu.

## Mở giao diện

- **Web:** chạy `FrontEnd/StartPreview.ps1`. Ba trang riêng: [khách hàng](http://127.0.0.1:4173/Web/KhachHang/TrangKhachHang.html), [nhân viên](http://127.0.0.1:4173/Web/NhanVien/TrangNhanVien.html), [giao hàng](http://127.0.0.1:4173/Web/NguoiGiaoHang/TrangGiaoHang.html). Dùng chung form/API đăng nhập, phiên từng tài liệu/tab độc lập.
- **Quản lý Windows Forms:** mở `QuanLyBanBanh.sln`, chạy project `LoViSong.Desktop`; hoặc `dotnet run --project FrontEnd/Desktop/LoViSong.Desktop.csproj`.
- [Hướng dẫn và ảnh giao diện](Docs/GiaoDien/README.md).
- [UC và màn hình tương ứng](Docs/GiaoDien/UseCaseScreenMap.md).
- [Hệ thống thiết kế hồng–trắng](design-system/lo-vi-song/MASTER.md).

UC-01 trên Web và Windows Forms; UC-02–UC-08 cho khách, UC-09 cho giao hàng và [UC-10 đối soát COD](Docs/DoiSoatCOD.md) cho nhân viên/Admin đã nối API thật. Windows Forms dùng .NET 8; Web buildless chưa cố định framework triển khai chính thức.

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

- Đã tạo project API và DAL, kết nối SQL Server trong Docker. [Hướng dẫn chạy API và kiểm tra kết nối](BackEnd/API/README.md).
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

Solution hiện chứa Windows Forms cùng các project API, DAL, BLL, Domain và Contracts. Web và Windows Forms đã nối [API đăng nhập UC-01](Docs/DangNhap.md); các UC đã nối dữ liệu thật được liệt kê bên dưới. Các file `.gitkeep` giúp Git lưu lại thư mục rỗng; có thể bỏ chúng khi thư mục đã có mã nguồn.

Web đã nối [đăng ký khách hàng UC-02](Docs/DangKy.md), tạo tài khoản và hồ sơ trong cùng giao dịch. Domain được xếp theo nhóm tác nhân → UC; lớp dùng chung chỉ có một bản, giữ thuộc tính và phương thức cùng file.

[UC-03 thông tin cá nhân](Docs/ThongTinCaNhan.md) đọc/sửa đúng hồ sơ của chủ phiên, thêm/sửa địa chỉ và đặt mặc định. Cập nhật không làm thay đổi thông tin nhận hàng trong đơn cũ.

[UC-04 xem bánh](Docs/XemBanh.md) đã đọc danh sách/chi tiết và khả dụng thật, không cần đăng nhập. Ngày 2026-11-30 đã nhập 8 bánh, 5 danh mục cùng dữ liệu mẫu cũ Web/Desktop theo yêu cầu người dùng; xem [quy tắc và kết quả nhập](Docs/DatabaseSchema.md#dữ-liệu-mẫu-đã-gộp-ngày-2026-11-30).

[UC-07 giỏ hàng](Docs/GioHang.md) đã nối thêm theo lựa chọn của người dùng: xem/thêm/sửa số lượng/xóa bánh thật theo khách đăng nhập. Không giữ tồn khi thêm giỏ. [UC-06 đặt bánh](Docs/DatBanh.md) đã nối API/SQL Server: kiểm tra giá/tồn, giữ lượng và tạo đơn COD trong một transaction, phí cố định 25.000đ do BackEnd tính.

[UC-09 kết quả giao hàng](Docs/UseCaseMapping.md#uc-09-đã-triển-khai) đã nối trang người giao với phân công thật, giao thành công/thu đủ COD/chốt tồn và báo giao thất bại; đã đối chiếu sơ đồ lớp và sequence 3.34–3.36. UC-13 phân công/đóng gói/giao lại chưa triển khai trong bước này.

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

Hiện cấu hình Docker chỉ chạy SQL Server. Database đã có schema 17 bảng, 104 cột theo tài liệu và các quyết định đã chốt; chưa có dữ liệu mẫu. API chạy trên Windows và kết nối database qua cổng 14330. Tạo schema bằng `Database/Scripts/01_CreateSchema.sql`, xác minh bằng `02_VerifySchema.sql` và kiểm tra ràng buộc bằng `03_TestConstraints.sql`. Cách chạy đầy đủ được ghi trong `Docs/DatabaseSchema.md`.

[UC-05 tìm kiếm/lọc bánh](Docs/TimKiemBanh.md) đã nối API trên màn hình menu: tìm tên, lọc mã danh mục, kết hợp và bỏ lọc; dùng lại lớp Banh và kết quả UC-04.
