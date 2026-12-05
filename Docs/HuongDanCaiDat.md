# Hướng dẫn cài đặt và chạy LÒ VI SÓNG

Cập nhật: 04/12/2026. Hướng dẫn chạy mã nguồn trên Windows, dùng SQL Server 2022 trong Docker, BackEnd .NET 8, Web và ứng dụng Windows Forms.

## 1. Công cụ cần cài

| Công cụ | Mục đích |
|---|---|
| Git | Tải mã nguồn; có thể tải ZIP thay thế |
| .NET 8 SDK | Biên dịch và chạy API, công cụ nhập mẫu, Windows Forms |
| Docker Desktop | Chạy SQL Server; chọn chế độ Linux containers |
| Node.js từ phiên bản 18 | Chạy máy chủ Web tĩnh; không cần cài npm package |
| SQL Server Management Studio (SSMS) | Kết nối database, chạy SQL và chuyển dữ liệu sang máy khác |
| Edge hoặc Chrome | Mở Web |

Visual Studio hoặc VS Code là tùy chọn để sửa mã. Nếu dùng Visual Studio, cài workload **ASP.NET and web development** và **.NET desktop development**, cùng SDK .NET 8. Windows Forms cần chạy trên Windows. Cài SDK 9/10 không thay thế việc cài runtime .NET 8 mà ứng dụng đang nhắm tới.

Kiểm tra trong PowerShell sau khi cài; mở terminal mới nếu lệnh chưa được nhận diện:

```powershell
git --version
dotnet --list-sdks
dotnet --list-runtimes
node --version
docker --version
docker compose version
```

Cần thấy SDK `8.0.x` và runtime `Microsoft.AspNetCore.App 8.0.x`, `Microsoft.WindowsDesktop.App 8.0.x`. Docker Desktop phải khởi động xong trước bước database.

## 2. Tải mã nguồn và mở đúng thư mục

Nếu chưa có mã nguồn:

```powershell
git clone https://github.com/TranTH0610/QuanLyBanBanh.git
cd QuanLyBanBanh
```

Nếu đang dùng máy hiện tại:

```powershell
cd "D:\2.C#C++\C #\PTTKHDT"
```

Các lệnh bên dưới đều chạy ở **thư mục gốc**, nơi có `compose.yaml`, `BackEnd`, `FrontEnd` và `Database`. Nếu tải ZIP, giải nén rồi mở PowerShell tại thư mục có các mục này.

## 3. Cấu hình SQL Server trong Docker

### 3.1. Tạo cấu hình mật khẩu trên máy mới

Chỉ sao chép khi `.env` chưa tồn tại:

```powershell
if (-not (Test-Path -LiteralPath '.env')) {
    Copy-Item -LiteralPath '.env.example' -Destination '.env'
}
notepad .env
```

Thay giá trị mẫu của `SQL_PASSWORD` bằng mật khẩu SQL Server riêng, có chữ hoa, chữ thường, số và ký tự đặc biệt. Lưu file. Không đưa `.env` lên Git hoặc chia sẻ ảnh chứa mật khẩu.

**Máy đã có database:** giữ mật khẩu hiện hành. Đổi `.env` không tự đổi mật khẩu `sa` trong volume SQL Server đã khởi tạo.

### 3.2. Khởi động và kiểm tra

```powershell
docker compose up -d sqlserver
docker compose ps
docker compose logs --tail 30 sqlserver
```

Lần đầu có thể cần tải image và chờ SQL Server khởi động. Trong log, tìm thông báo SQL Server sẵn sàng nhận kết nối. Thông số kết nối từ Windows:

| Mục | Giá trị |
|---|---|
| Server | `127.0.0.1,14330` |
| Authentication | SQL Server Authentication |
| User | `sa` |
| Password | Giá trị đang dùng trong `.env` |
| Database | `QuanLyBanBanh` |
| Chứng chỉ | Bật **Trust server certificate** khi phát triển cục bộ |

## 4. Chuẩn bị database

Chọn một trong hai trường hợp sau.

### 4.1. Máy hiện tại đã có dữ liệu

Không cần tạo lại hoặc nhập lại mẫu. Chạy `Database/Scripts/02_VerifySchema.sql` trong SSMS để đối chiếu schema nếu cần kiểm tra cài đặt. Giữ dữ liệu và tài khoản hiện có, rồi sang bước 5.

### 4.2. Cài trên máy mới

**Cách A — dùng một file SQL đầy đủ, gồm tài khoản Admin:**

1. Lấy file `Database/C6_Nhom7_DB.sql` từ bản đóng gói riêng của dự án. File được Git bỏ qua vì chứa dữ liệu khách và giá trị băm mật khẩu; tải/clone repository sẽ không tự có file này.
2. Trên máy mới, khởi động SQL Server theo bước 3, mở SSMS và kết nối tới `127.0.0.1,14330`.
3. Chọn **File → Open → File**, mở `C6_Nhom7_DB.sql`.
4. Chạy **toàn bộ file** bằng F5/Execute. Không cần bật SQLCMD Mode hoặc chạy thêm script 00/01. Không bôi chọn riêng phần INSERT hoặc sửa bỏ điều kiện kiểm tra đầu file.
5. Thành công khi xuất hiện `DA HOAN TAT: schema va du lieu da duoc phuc hoi.`. Nhấn Refresh trong Object Explorer để thấy database `QuanLyBanBanh`.
6. Tiếp tục cấu hình API ở bước 5 của hướng dẫn này. Không nhập mẫu lại ở bước 6 khi đã dùng file đầy đủ.

File là bản chụp ngày 04/12/2026, gồm 17 bảng, 104 cột và 102 dòng tại thời điểm xuất, giữ tài khoản/mật khẩu ứng dụng đã có ở máy nguồn. Khóa JWT và mật khẩu SQL Server không nằm trong file; phải cấu hình riêng trên máy đích. File đã được thử phục hồi vào database tạm và đối chiếu dữ liệu từng ô, ràng buộc và bộ đếm tự tăng.

**Database đích phải chưa tồn tại.** File chủ động dừng khi đã có `QuanLyBanBanh`, không xóa hoặc ghi đè database đó. Nếu database đã tồn tại thì dùng dữ liệu hiện có hoặc chuẩn bị một SQL Server riêng để phục hồi, không tự xóa dữ liệu. Nếu phục hồi gặp lỗi sau khi tạo database, giao dịch schema/dữ liệu sẽ rollback nhưng database trống có thể còn lại; cần kiểm tra trước khi chạy lại.

Khi muốn lấy dữ liệu mới hơn bản chụp, có thể xuất lại bằng SSMS: nhấp phải database nguồn → **Tasks → Generate Scripts** → chọn toàn bộ đối tượng → **Advanced → Types of data to script = Schema and data**, đích SQL Server 2022. Bảo quản file xuất riêng, không commit lên Git.

**Cách B — tạo database trống từ mã nguồn:**

Trong SSMS, mở và chạy lần lượt:

1. `Database/Scripts/00_CreateDatabase.sql`: tạo database nếu chưa có.
2. `Database/Scripts/01_CreateSchema.sql`: tạo các bảng còn thiếu.
3. `Database/Scripts/02_VerifySchema.sql`: đối chiếu 17 bảng, 104 cột và ràng buộc.

Khi có báo sai lệch, dừng và kiểm tra thông báo; không bỏ qua rồi tiếp tục nhập dữ liệu. Script 01 không tự nâng cấp cấu trúc bảng đã tồn tại. Không cần chạy bộ kiểm tra nghiệp vụ để cài đặt; `03_TestConstraints.sql` là kiểm tra ràng buộc riêng, không phải script dữ liệu mẫu.

**Lưu ý Admin trên database trống:** công cụ nhập mẫu hiện chỉ tạo khách hàng, nhân viên và người giao hàng. `05_BoSungHoSoAdmin.sql` chỉ bổ sung hồ sơ cho tài khoản `CauChanToDi` đã tồn tại, không tạo tài khoản/mật khẩu. Để dùng Desktop với Admin có sẵn, dùng Cách A. Nếu không còn database nguồn, dự án cần thêm bước cấp Admin ban đầu; hướng dẫn này không giả định tài khoản đã tự được tạo hoặc cho phép đăng ký công khai thành Admin.

## 5. Cấu hình kết nối và khóa đăng nhập cho API

Chỉ tạo file cấu hình nếu chưa có:

```powershell
if (-not (Test-Path -LiteralPath 'BackEnd/API/appsettings.Local.json')) {
    Copy-Item -LiteralPath 'BackEnd/API/appsettings.Local.example.json' `
        -Destination 'BackEnd/API/appsettings.Local.json'
}
notepad BackEnd/API/appsettings.Local.json
```

Trong `ConnectionStrings:QuanLyBanBanh`, thay `YOUR_SQL_PASSWORD` bằng mật khẩu SQL Server đang dùng. Giữ server `127.0.0.1,14330`, database `QuanLyBanBanh` và các tùy chọn kết nối trong file mẫu. Nếu mật khẩu chứa ký tự đặc biệt của JSON hoặc chuỗi kết nối, phải mã hóa/đặt dấu nháy đúng cú pháp tương ứng.

Sinh khóa ký JWT nếu khóa đang trống bằng đoạn sau. Đoạn này dùng được trong Windows PowerShell 5.1, không in khóa ra màn hình và không thay khóa đã có:

```powershell
$duongDanCauHinh = Join-Path (Get-Location) 'BackEnd/API/appsettings.Local.json'
$cauHinh = Get-Content -LiteralPath $duongDanCauHinh -Raw | ConvertFrom-Json

if ([string]::IsNullOrWhiteSpace($cauHinh.DangNhap.KhoaKy)) {
    $cacByteKhoa = New-Object byte[] 48
    $boSinhNgauNhien = [Security.Cryptography.RandomNumberGenerator]::Create()

    try {
        $boSinhNgauNhien.GetBytes($cacByteKhoa)
        $cauHinh.DangNhap.KhoaKy = [Convert]::ToBase64String($cacByteKhoa)
    }
    finally {
        $boSinhNgauNhien.Dispose()
    }

    $cauHinh | ConvertTo-Json -Depth 5 |
        Set-Content -LiteralPath $duongDanCauHinh -Encoding UTF8
}
```

`appsettings.Local.json` được Git bỏ qua. Không gửi file này kèm bài nộp công khai. API không tự đọc mật khẩu từ `.env`; hai cấu hình phải khớp. Nếu đã đặt biến môi trường cấu hình API, chúng được ưu tiên hơn file JSON.

## 6. Nhập dữ liệu mẫu trên database mới — tùy chọn

Bỏ qua nếu đã chuyển database đầy đủ hoặc đang dùng dữ liệu thật. Phần này cần hoàn tất schema và cấu hình kết nối ở trên; chưa cần khởi động API.

Công cụ đọc `Database/DuLieuMau/DuLieuDaGop.json`. Các tài khoản mới sẽ dùng mật khẩu bạn nhập ở bước này; công cụ chỉ lưu giá trị băm và giữ nguyên mật khẩu tài khoản đã tồn tại.

Nhập mật khẩu kín trong PowerShell:

```powershell
$matKhauNhap = Read-Host 'Mật khẩu ứng dụng cho các tài khoản mẫu mới' -AsSecureString
$thongTinDangNhap = New-Object System.Management.Automation.PSCredential('mau', $matKhauNhap)
$env:LOVISONG_MAT_KHAU_MAU = $thongTinDangNhap.GetNetworkCredential().Password
```

Nhập mẫu rồi xóa biến mật khẩu khỏi tiến trình, kể cả khi lệnh báo lỗi:

```powershell
try {
    dotnet run --project Database/CongCu/NhapDuLieuMau/LoViSong.NhapDuLieuMau.csproj -p:EnableProjectDataOnBuild=false
    if ($LASTEXITCODE -ne 0) {
        throw 'Chưa nhập được dữ liệu mẫu. Kiểm tra thông báo của công cụ.'
    }
}
finally {
    Remove-Item Env:LOVISONG_MAT_KHAU_MAU -ErrorAction SilentlyContinue
    Remove-Variable matKhauNhap, thongTinDangNhap -ErrorAction SilentlyContinue
}
```

Kết quả thành công có thông báo hoàn tất giao dịch nhập. Công cụ không xóa/reset database, không ghi đè hồ sơ/tài khoản đã có; gặp trùng danh tính khác nhau sẽ dừng. Có thể chạy `Database/Scripts/04_KiemTraDuLieuMau.sql` trong SSMS để kiểm tra riêng dữ liệu vừa nhập.

| Tài khoản mẫu | Vai trò | Giao diện |
|---|---|---|
| `khachhang01`, `khachhang02` | Khách hàng | Web khách hàng |
| `nhanvien01` | Nhân viên | Web nhân viên |
| `giaohang01` | Người giao hàng | Web giao hàng |
| `CauChanToDi` | Admin | Desktop; chỉ có khi database đã được cấp tài khoản này |

Mật khẩu SQL Server và mật khẩu tài khoản ứng dụng là hai loại khác nhau. Khi chuyển database, dùng mật khẩu ứng dụng hiện có ở database nguồn; không mặc định rằng nhập mẫu đã đổi mật khẩu cũ. Khách hàng cũng có thể đăng ký tài khoản mới trên Web.

## 7. Chạy API

Trong PowerShell thứ nhất, tại thư mục gốc:

```powershell
dotnet run --project BackEnd/API/LoViSong.API.csproj -p:EnableProjectDataOnBuild=false
```

Lần đầu cần Internet để khôi phục các NuGet package. Khi thấy `Now listening on: http://localhost:5080`, giữ terminal mở.

Mở [kiểm tra database](http://localhost:5080/health/database). Kết nối đạt khi trả HTTP 200 với trạng thái Healthy. Có thể kiểm tra bằng PowerShell khác:

```powershell
(Invoke-WebRequest -UseBasicParsing 'http://localhost:5080/health/database').StatusCode
```

`http://localhost:5080/` là địa chỉ API; trang gốc có thể trả 404 vì không có endpoint `/`. Đây không phải địa chỉ giao diện Web.

## 8. Chạy Web

Mở PowerShell thứ hai tại thư mục gốc, giữ API đang chạy:

```powershell
node FrontEnd/preview.mjs
```

Hoặc dùng script có sẵn:

```powershell
.\FrontEnd\StartPreview.ps1
```

Giữ terminal mở và truy cập trang theo tác nhân:

| Tác nhân | Địa chỉ |
|---|---|
| Khách hàng | http://127.0.0.1:4173/Web/KhachHang/TrangKhachHang.html |
| Nhân viên | http://127.0.0.1:4173/Web/NhanVien/TrangNhanVien.html |
| Người giao hàng | http://127.0.0.1:4173/Web/NguoiGiaoHang/TrangGiaoHang.html |

Dùng chung form đăng nhập; API xác định vai trò và Web chuyển đến trang tương ứng. Mỗi tài liệu/tab có phiên riêng trong bộ nhớ; tải lại toàn bộ trang cần đăng nhập lại. Admin dùng Desktop.

Không mở HTML bằng `file://` hoặc Live Server ở cổng khác. Cấu hình mặc định cho phép Web ở `127.0.0.1:4173` và `localhost:4173`. Web không cần `npm install` hoặc bước build.

## 9. Chạy Desktop quản lý

Mở PowerShell khác tại thư mục gốc, giữ Docker và API đang chạy:

```powershell
dotnet run --project FrontEnd/Desktop/LoViSong.Desktop.csproj -p:EnableProjectDataOnBuild=false
```

Đây là ứng dụng C# Windows Forms, không mở bằng đường dẫn Web. Đăng nhập bằng tài khoản ADMIN đã có trong database. Nếu dùng Visual Studio, mở `QuanLyBanBanh.sln`, đặt `LoViSong.Desktop` làm Startup Project rồi nhấn F5; API vẫn cần chạy riêng.

Desktop mặc định gọi `http://127.0.0.1:5080`. Nếu đã đổi cổng API, đặt `LOVISONG_API_URL` trong terminal khởi chạy Desktop. Với Web, sửa meta `dia-chi-api` trong các trang HTML tác nhân và điều chỉnh nguồn CORS nếu đổi cổng Web. Khi chạy theo hướng dẫn này không cần đổi các cấu hình đó.

## 10. Kiểm tra sau cài đặt

Chỉ kiểm tra phần cần dùng:

1. Docker báo SQL Server đang chạy; `/health/database` trả HTTP 200.
2. Web khách hiển thị danh sách bánh sau khi nhập/chuyển dữ liệu.
3. Đăng nhập nhân viên và giao hàng bằng tài khoản đúng vai trò.
4. Desktop mở được form đăng nhập, tài khoản ADMIN mở được trang quản lý.

Để kiểm tra luồng giao hàng: nhân viên **Xác nhận đơn → Bắt đầu chuẩn bị → Phân công & bàn giao**, chọn đúng người giao và xác nhận đã bàn giao thực tế. Sau bước cuối, người giao được phân công tải lại danh sách để thấy đơn. Chỉ xác nhận đơn chưa làm đơn xuất hiện ở người giao.

## 11. Lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| `dotnet` hoặc `node` không được nhận diện | Cài công cụ tương ứng, đóng và mở terminal mới; kiểm tra PATH. |
| MSB4062, `WriteProjectDataSliceTask`, thiếu `System.Runtime 10.0.0.0` | Dùng lệnh `dotnet run` có `-p:EnableProjectDataOnBuild=false` như trên. Nếu còn lỗi, mở PowerShell ngoài VS Code rồi chạy lại. Lỗi phát sinh từ tác vụ C# Dev Kit, không cần sửa lớp nghiệp vụ. |
| Không tìm thấy runtime .NET 8 | Cài .NET 8 SDK; Desktop cần thêm runtime Windows Desktop 8 nếu chưa có. |
| Script `.ps1` bị chặn | Dùng `node FrontEnd/preview.mjs` cho Web và `dotnet run` cho Desktop như trên; không cần đổi chính sách toàn máy. |
| Không kết nối Docker daemon | Mở Docker Desktop, chờ engine khởi động và kiểm tra Linux containers. |
| SQL Server thoát ngay sau khi chạy | Xem log container; kiểm tra yêu cầu mật khẩu và tài nguyên Docker. |
| SQL báo đăng nhập `sa` thất bại | Đối chiếu mật khẩu database hiện hành với `appsettings.Local.json`; sửa `.env` không đổi mật khẩu của database đã có. |
| API báo thiếu khóa đăng nhập | Thực hiện bước 5; bảo đảm khóa `DangNhap:KhoaKy` có tối thiểu 32 byte. |
| Database chưa tồn tại hoặc thiếu bảng | Thực hiện bước 4 và đọc kết quả `02_VerifySchema.sql`; không reset dữ liệu để xử lý. |
| Cổng 4173, 5080 hoặc 14330 đang được dùng | Kiểm tra cửa sổ/dịch vụ đã chạy trước đó; dùng phiên đang chạy hoặc dừng đúng tiến trình cũ. Không mở hai bản cùng cổng. |
| API báo không ghi đè được DLL/EXE | Dừng đúng API/Desktop cũ bằng Ctrl+C hoặc đóng ứng dụng trước khi build lại. |
| Web không kết nối được máy chủ | Kiểm tra API đang chạy, health đạt, meta địa chỉ API đúng và Web mở ở cổng 4173. |
| CSS/giao diện chưa cập nhật | Nhấn Ctrl+F5; thao tác này có thể yêu cầu đăng nhập lại. |
| Web đăng nhập được nhưng Desktop bị từ chối | Kiểm tra vai trò ADMIN và hồ sơ Admin trong database. Database trống nhập mẫu không tự có Admin. |
| Chạy script 05 báo không có `CauChanToDi` | Script chỉ bổ sung hồ sơ, không tạo tài khoản. Dùng database nguồn có Admin theo bước 4.2 Cách A. |
| Mất phiên sau khi tải lại trang | Đây là hành vi hiện tại: phiên Web chỉ lưu trong bộ nhớ của tài liệu/tab. Đăng nhập lại. |

Không chụp/chia sẻ connection string, khóa ký, mật khẩu hoặc token khi gửi lỗi. Chỉ gửi thông báo lỗi đã bỏ thông tin bí mật.

## 12. Dừng và chạy lại lần sau

Dừng Web/API bằng Ctrl+C tại đúng terminal; đóng cửa sổ Desktop. Dừng SQL Server khi không cần:

```powershell
docker compose stop sqlserver
```

Dữ liệu được giữ trong volume `sqlserver_data`. Không chạy `docker compose down -v` nếu cần giữ database.

Các lần sau không cần tạo schema, nhập mẫu hoặc sinh lại khóa. Chạy lại ba lệnh ở các terminal riêng:

```powershell
# Terminal 1: database và API
docker compose up -d sqlserver
dotnet run --project BackEnd/API/LoViSong.API.csproj -p:EnableProjectDataOnBuild=false
```

```powershell
# Terminal 2: Web
node FrontEnd/preview.mjs
```

```powershell
# Terminal 3: Desktop nếu cần
dotnet run --project FrontEnd/Desktop/LoViSong.Desktop.csproj -p:EnableProjectDataOnBuild=false
```

Tài liệu đối chiếu: [schema và dữ liệu mẫu](DatabaseSchema.md), [cấu hình API](../BackEnd/API/README.md), [đăng nhập](DangNhap.md). Hướng dẫn này chỉ mô tả cài đặt cục bộ; không phải hướng dẫn triển khai lên Internet.
