# Đăng nhập UC-01

Phạm vi bước 2–3, ngày 2026-11-29: BackEnd xác thực chung cho khách hàng, nhân viên, người giao hàng và Admin. Web và Windows Forms đã gọi cùng API UC-01. Không thay đổi schema hoặc tạo tài khoản mẫu thường trực.

## Vị trí mã nguồn

| Tầng | File | Trách nhiệm |
|---|---|---|
| Domain | `BackEnd/Domain/DungChung/UC01_DangNhap/TaiKhoan.cs` | Sáu thuộc tính và bốn phương thức UC-01 trong cùng lớp, đúng sơ đồ |
| Domain | `BackEnd/Domain/DungChung/UC01_DangNhap/IKiemTraMatKhau.cs` | Hợp đồng kiểm tra giá trị băm, không phụ thuộc giao diện |
| Domain | `BackEnd/Domain/DungChung/UC01_DangNhap/IKhoTaiKhoan.cs` | Hợp đồng tra cứu tài khoản dùng chung |
| DAL | `BackEnd/DAL/Repositories/KhoTaiKhoan.cs` | Đọc bảng TAI_KHOAN bằng tham số SQL |
| BLL | `BackEnd/BLL/DungChung/UC01_DangNhap/DichVuDangNhap.cs` | Điều phối UC-01 cho bốn vai trò |
| BLL | `BackEnd/BLL/DungChung/UC01_DangNhap/KetQuaDangNhap.cs` | Kết quả xác thực nội bộ |
| Contracts | `BackEnd/Contracts/Requests/DungChung/UC01_DangNhap/YeuCauDangNhap.cs` | DTO tên đăng nhập và mật khẩu |
| Contracts | `BackEnd/Contracts/Responses/DungChung/UC01_DangNhap/PhanHoiDangNhap.cs` | DTO phiên, không có mật khẩu hoặc giá trị băm |
| API | `BackEnd/API/Controllers/DungChung/UC01_DangNhap/DieuKhienDangNhap.cs` | Nhận yêu cầu và trả mã HTTP |
| API | `BackEnd/API/Authorization/BoKiemTraMatKhau.cs` | Đối chiếu mật khẩu bằng PasswordHasher của ASP.NET Core Identity |
| API | `BackEnd/API/Authorization/BoTaoPhienDangNhap.cs` | Ký JWT với vai trò từ database |
| API | `BackEnd/API/Configuration/CauHinhDangNhap.cs` | Đọc, kiểm tra cấu hình và quy tắc xác thực JWT |
| API | `BackEnd/API/Configuration/DangKyDichVuDangNhap.cs` | Đăng ký phụ thuộc, authentication và authorization |
| Kiểm tra | `BackEnd/KiemThu/UC01_DangNhap/KiemThuDangNhap.cs` | Kiểm tra riêng UC-01 qua HTTP và SQL Server thật |

Các project mới có tên `LoViSong.MoHinh.csproj`, `LoViSong.NghiepVu.csproj`, `LoViSong.HopDong.csproj`. Domain và DAL dùng chung; không sao chép theo tác nhân hay UC. Không đổi tên các file cũ ngoài phạm vi yêu cầu.

Đối chiếu mục 4.3.1 của tài liệu: `TaiKhoan.cs` giữ sáu thuộc tính và đủ bốn phương thức UC-01 dưới đây trong cùng lớp:

```csharp
public TaiKhoan? TimTheoTen(string tenDangNhap)
public bool KiemTraMatKhau(string matKhauNhap)
public bool KiemTraHoatDong()
public string LayVaiTro()
```

BLL gọi `TaiKhoan.TimTheoTen`, sau đó gọi các hành vi trên tài khoản tìm được. Constructor nhận kho tài khoản và bộ kiểm tra băm để các phương thức không phải nhận thêm tham số kỹ thuật. DAL thực hiện SQL phía sau `TimTheoTen`; không thay thế hoặc xóa phương thức này khỏi lớp. Tra cứu dùng lời gọi đồng bộ để giữ kiểu trả về `TaiKhoan?` trong sơ đồ, không chặn một Task bằng `.Result` hoặc `.GetAwaiter().GetResult()`. Các phương thức tạo tài khoản, đổi trạng thái và tìm theo mã thuộc UC khác sẽ triển khai khi làm UC tương ứng.

Thư mục phần xử lý riêng tuân theo tầng → tác nhân/nhóm dùng chung → UC. UC-01 dành cho mọi tác nhân nên đặt trong `DungChung/UC01_DangNhap`. Domain, DAL và cấu hình/bảo mật dùng chung vẫn nằm ngoài thư mục UC.

## API

`POST http://localhost:5080/api/dang-nhap`, Content-Type `application/json`:

```json
{
  "tenDangNhap": "ten_tai_khoan_da_co",
  "matKhau": "mat_khau_cua_tai_khoan"
}
```

Tên đăng nhập tối đa 50 ký tự, được bỏ khoảng trắng hai đầu khi tra cứu. Mật khẩu giữ nguyên để đối chiếu, kể cả khoảng trắng. Không nhận vai trò từ người gọi.

Khi thành công, HTTP 200 trả `maTaiKhoan`, `tenDangNhap`, `vaiTro`, `maTruyCap` và `hetHanLuc` (UTC). Mã truy cập là JWT ký HMAC-SHA256, có `sub` là mã tài khoản, `unique_name`, `role`, `jti`, nơi phát hành, nơi sử dụng và thời hạn. Các yêu cầu có bảo vệ ở các bước sau gửi `Authorization: Bearer <maTruyCap>` và khai báo quyền tại API bằng `[Authorize]` / `[Authorize(Roles = "...")]`.

| Trường hợp | HTTP |
|---|---|
| Thiếu tên/mật khẩu hoặc tên quá dài | 400 |
| Sai tên hoặc mật khẩu; giá trị băm không hợp lệ | 401 |
| Đúng mật khẩu nhưng trạng thái LOCKED hoặc INACTIVE | 403 |
| Lỗi truy cập SQL Server | 503 |

Kiểm tra mật khẩu trước khi thông báo tài khoản không hoạt động. Chỉ `ACTIVE` được mở phiên. Vai trò lấy từ `TAI_KHOAN.vai_tro`: `KHACH_HANG`, `NHAN_VIEN`, `GIAO_HANG`, `ADMIN`. Không chuyển hướng hoặc phân quyền chỉ dựa trên lựa chọn vai trò ở FrontEnd.

`mat_khau_bam` sử dụng định dạng PasswordHasher của ASP.NET Core Identity (IdentityV3 khi tạo mới), không lưu mật khẩu thô. API đăng ký khách hàng UC-02 đã triển khai, xem Docs/DangKy.md; không tự tạo tài khoản mẫu thường trực. Khi triển khai tạo tài khoản, dùng cùng định dạng băm; không tự ghi SHA-256 hay chuỗi mật khẩu vào cột này.

## Giao diện đã nối API — bước 3

| Thành phần | Vị trí |
|---|---|
| Form Web dùng chung | `FrontEnd/Web/DungChung/UC01_DangNhap/GiaoDienDangNhap.js` |
| Gửi form, chống gửi lặp, hủy khi đổi trang | `FrontEnd/Web/DungChung/UC01_DangNhap/XuLyDangNhap.js` |
| Phiên Web trong bộ nhớ và chọn trang theo vai trò | `FrontEnd/Web/DungChung/UC01_DangNhap/PhienDangNhap.js` |
| Khách HTTP Web | `FrontEnd/Web/ApiClients/DungChung/UC01_DangNhap/KhachDangNhap.js` |
| Form quản lý Windows Forms | `FrontEnd/Desktop/DangNhap/UC01_DangNhap/FrmDangNhap.cs` |
| Khách HTTP Desktop và phiên trong bộ nhớ | `FrontEnd/Desktop/ApiClients/DungChung/UC01_DangNhap/KhachDangNhap.cs` |
| Kiểm tra Web | `FrontEnd/Web/KiemThu/UC01_DangNhap/KiemTraDangNhap.cjs` |
| Kiểm tra form native | `FrontEnd/Desktop/KiemThu/UC01_DangNhap/KiemTraDangNhap.cs` |

Web có ba tài liệu HTML riêng: `KhachHang/TrangKhachHang.html` (KHACH_HANG), `NhanVien/TrangNhanVien.html#staff/orders` (NHAN_VIEN), `NguoiGiaoHang/TrangGiaoHang.html#driver` (GIAO_HANG), tương đối dưới FrontEnd/Web. Cả ba dùng chung form/API đăng nhập. Sau xác thực, TrangTheoTacNhan.js đổi URL và giao diện sang đúng tác nhân API trả về; giữ phiên trong bộ nhớ tài liệu hiện tại bằng history.replaceState, không truyền token qua URL/lưu trữ trình duyệt.

Liên kết đổi tác nhân tải tài liệu HTML riêng; trang mới không nhận phiên của trang cũ. Các tab trong cùng trình duyệt đăng nhập/đăng xuất độc lập; tải lại toàn bộ trang cần đăng nhập lại. Tham số role cũ chỉ chuyển đến trang đăng nhập tương ứng, không cấp quyền. Tài khoản ADMIN được hướng dẫn dùng Windows Forms và không được lưu phiên trên Web. Desktop chỉ mở FrmQuanLy sau khi API trả phiên ADMIN hợp lệ. Các vùng tài khoản hiển thị tên đăng nhập do API cung cấp.

Kiểm tra riêng thay đổi này: FrontEnd/Web/KiemThu/UC01_DangNhap/KiemTraTrangTheoTacNhan.cjs, 12 trường hợp Web với tài khoản mẫu đã nhập. Cần LOVISONG_MAT_KHAU_MAU và Playwright; có thể đặt LOVISONG_API_URL để dùng API kiểm tra cổng riêng. Các trường hợp gồm ba tab cùng context độc lập, logout/reload một tab, tab mới chưa có phiên, sai mật khẩu, chuyển trang theo vai trò từ form dùng chung, quay về trang khách không mang phiên nhân viên, logo giữ đúng trang và phiên không nằm trong localStorage/sessionStorage. Không chạy lại các UC nghiệp vụ hoặc bộ kiểm tra BackEnd vì không sửa chúng.

Form báo đang xử lý, khóa nút trong lúc chờ, giữ dữ liệu khi lỗi và xóa mật khẩu sau thành công. Web hủy yêu cầu khi chuyển trang; Desktop hủy khi đóng form. Thời gian chờ HTTP tối đa 10 giây. Không ghi mật khẩu, mã truy cập vào localStorage/sessionStorage hoặc file. Web tải lại trang cần đăng nhập lại; phiên hết hạn khi trang đang mở sẽ quay về đăng nhập. Nút kết thúc phiên chỉ xóa phiên cục bộ; chưa có API thu hồi JWT.

Địa chỉ API Web nằm trong meta `dia-chi-api` của `FrontEnd/Web/index.html`, mặc định `http://127.0.0.1:5080`. Desktop dùng biến môi trường `LOVISONG_API_URL`, cùng giá trị mặc định. CORS trong `Web:NguonChoPhep` của API chỉ cho phép hai nguồn phát triển `http://127.0.0.1:4173` và `http://localhost:4173`, các phương thức GET/POST/PUT và header Content-Type/Authorization để phục vụ UC-01–UC-03. Không dùng nguồn cho phép `*`.

UC-03 hồ sơ và địa chỉ đã nối API thật, xem ThongTinCaNhan.md. Các màn hình đơn, COD, tồn… vẫn là dữ liệu minh họa. Đăng ký UC-02 đã nối API và chuyển về đăng nhập sau thành công; xem DangKy.md. Việc chặn route ở Web chỉ hỗ trợ điều hướng; các API nghiệp vụ tương lai vẫn phải kiểm tra quyền phía BackEnd. Không coi dữ liệu mẫu là hồ sơ hoặc đơn thật của tài khoản vừa đăng nhập.

Để chạy, mở API như hướng dẫn ở `BackEnd/API/README.md`, sau đó chạy `FrontEnd/StartPreview.ps1` hoặc `FrontEnd/Desktop/StartDesktop.ps1`. Đăng nhập cần tài khoản đã có với giá trị băm đúng định dạng; bước này không tự tạo tài khoản thường trực.

## Cau hinh phien

`BackEnd/API/appsettings.json` chứa nơi phát hành `LoViSong.API`, nơi sử dụng `LoViSong.FrontEnd`, thời hạn 30 phút. Khóa ký riêng nằm tại `DangNhap:KhoaKy` trong `BackEnd/API/appsettings.Local.json` (Git bỏ qua), hoặc biến môi trường `DangNhap__KhoaKy`. Khóa tối thiểu 32 byte; thời hạn cho phép 1–60 phút. API dừng khởi động nếu thiếu cấu hình hợp lệ.

Máy hiện tại đã được tạo khóa ký ngẫu nhiên trong file cục bộ. Trên máy mới, sau khi sao chép `appsettings.Local.example.json` và cấu hình SQL Server, chạy đoạn PowerShell sau tại thư mục gốc để sinh khóa mà không in khóa ra màn hình:

```powershell
$duongDanCauHinh = Join-Path (Get-Location) 'BackEnd/API/appsettings.Local.json'
$cauHinh = Get-Content -LiteralPath $duongDanCauHinh -Raw | ConvertFrom-Json -AsHashtable
$cauHinh['DangNhap'] = @{
    KhoaKy = [Convert]::ToBase64String(
        [Security.Cryptography.RandomNumberGenerator]::GetBytes(48)
    )
}
$cauHinh | ConvertTo-Json -Depth 5 |
    Set-Content -LiteralPath $duongDanCauHinh -Encoding utf8
```

Không đưa file cục bộ, khóa ký, mật khẩu hoặc mã truy cập lên Git/log. Thay khóa sẽ làm các phiên đã phát hành không còn hợp lệ. Phiên hiện có thời hạn ngắn; kiểm tra trạng thái tài khoản diễn ra lúc đăng nhập. Thu hồi tức thời khi khóa tài khoản trong lúc phiên còn hạn cần được xử lý cùng UC quản lý tài khoản, chưa được triển khai ở đây.

## Kiểm tra đúng phạm vi

Mở SQL Server Docker, chạy từ thư mục gốc:

```powershell
dotnet run --project BackEnd/KiemThu/UC01_DangNhap/LoViSong.KiemThuDangNhap.csproj
```

Bộ kiểm tra mở API trên cổng riêng, tạo tài khoản tạm có tên duy nhất rồi dọn trong `finally`. Chỉ thao tác các tài khoản do chính lần chạy tạo, không thêm dữ liệu mẫu thường trực. Kiểm tra bốn vai trò, chống tự nâng vai trò từ yêu cầu, chữ ký/thời hạn phiên, sai mật khẩu, tên không tồn tại, LOCKED/INACTIVE, giá trị băm hỏng, khoảng trắng mật khẩu, dữ liệu thiếu/quá dài và tên chứa cú pháp SQL.

Không chạy lại giao diện hoặc các UC khác. Chạy tại thư mục gốc và cấu hình build Debug mặc định vì bộ kiểm tra khởi động DLL API trong `bin/Debug/net8.0`.

Kết quả ngày 2026-11-29: build BackEnd thành công với 0 lỗi, 0 cảnh báo; đạt 17 trường hợp UC-01 qua HTTP và SQL Server thật. Tài khoản tạm đã được dọn sau kiểm tra.

### Chỉ kiểm tra kết nối giao diện UC-01

Build riêng Desktop, sau đó dùng bộ kiểm tra có tài khoản tạm và API trên cổng riêng:

```powershell
dotnet build FrontEnd/Desktop/LoViSong.Desktop.csproj
dotnet run --project BackEnd/KiemThu/UC01_DangNhap/LoViSong.KiemThuDangNhap.csproj -- --giao-dien
```

Chế độ `--giao-dien` không chạy lại 17 trường hợp của bộ kiểm tra API. Thêm `--web` hoặc `--desktop` để chỉ chạy giao diện bị ảnh hưởng. Kiểm tra Web cần Node.js, Playwright và Edge; có thể đặt `LOVISONG_PLAYWRIGHT` tới thư mục module Playwright đã cài và `LOVISONG_BROWSER` tới trình duyệt. Các thông tin tài khoản tạm chỉ truyền qua môi trường tiến trình con, không in ra log. Bộ kiểm tra tự dọn tài khoản tạm sau khi hoàn tất hoặc gặp lỗi.

Kết quả bước 3 ngày 2026-11-29: API và Desktop build với 0 lỗi, 0 cảnh báo. Đạt 12 trường hợp Web trên màn hình 375 px và 6 trường hợp form Windows Forms qua API/SQL Server thật. Web kiểm tra thêm gửi lặp, lỗi mạng, phiên giả trong localStorage và hủy phản hồi cũ khi đổi trang. Tài khoản tạm đã được dọn; không chạy lại các UC nghiệp vụ khác.

Nguồn thư viện: [Microsoft JwtBearer 8.0.34](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer/8.0.34), [cấu hình PasswordHasher](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-8.0#password-hasher-options).
