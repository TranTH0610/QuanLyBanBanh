# Đăng ký khách hàng UC-02

Bước 4, ngày 2026-11-29: triển khai API và form Web UC-02. Chỉ tạo tài khoản khách hàng; không triển khai đăng ký nhân viên hoặc quản lý. Không thay đổi schema 17 bảng/104 cột, không thêm tài khoản mẫu thường trực.

## Cấu trúc theo tác nhân và UC

| Thành phần | File |
|---|---|
| Lớp tài khoản dùng chung UC-01/UC-02 | `BackEnd/Domain/DungChung/UC01_DangNhap/TaiKhoan.cs` |
| Lớp khách hàng | `BackEnd/Domain/KhachHang/UC02_DangKy/KhachHang.cs` |
| Hợp đồng kho | Cùng thư mục với lớp: `IKhoTaiKhoan.cs`, `IKhoKhachHang.cs` |
| Điều phối đăng ký | `BackEnd/BLL/KhachHang/UC02_DangKy/DichVuDangKy.cs` |
| Kết quả và hợp đồng băm | `BackEnd/BLL/KhachHang/UC02_DangKy/KetQuaDangKy.cs`, `IBamMatKhau.cs` |
| Controller | `BackEnd/API/Controllers/KhachHang/UC02_DangKy/DieuKhienDangKy.cs` |
| DTO yêu cầu | `BackEnd/Contracts/Requests/KhachHang/UC02_DangKy/YeuCauDangKy.cs` |
| DTO phản hồi | `BackEnd/Contracts/Responses/KhachHang/UC02_DangKy/PhanHoiDangKy.cs` |
| Form Web | `FrontEnd/Web/KhachHang/UC02_DangKy/GiaoDienDangKy.js` |
| Xử lý form | `FrontEnd/Web/KhachHang/UC02_DangKy/XuLyDangKy.js` |
| Khách HTTP | `FrontEnd/Web/ApiClients/KhachHang/UC02_DangKy/KhachDangKy.js` |
| Kiểm tra API và giao dịch | `BackEnd/KiemThu/UC02_DangKy/KiemThuDangKy.cs` |
| Kiểm tra form | `FrontEnd/Web/KiemThu/UC02_DangKy/KiemTraDangKy.cjs` |

Domain được xếp theo nhóm tác nhân → UC. Lớp dùng chung chỉ có một bản; UC-02 tham chiếu lại `TaiKhoan` của nhóm `DungChung/UC01_DangNhap`. DAL dùng chung `KhoTaiKhoan.cs`, `KhoKhachHang.cs` tại `BackEnd/DAL/Repositories`; không sao chép kho theo UC. `BackEnd/DAL/GiaoDichDuLieu.cs` thực hiện hợp đồng `BackEnd/Domain/DungChung/IGiaoDichDuLieu.cs`.

## Đối chiếu sơ đồ lớp

Thuộc tính và phương thức của mỗi lớp nằm chung một file:

- `TaiKhoan`: giữ sáu thuộc tính; thêm đúng `KiemTraTrungTen(string): bool` và `TaoTaiKhoan(string, string, string): TaiKhoan` của mục 4.3.1. Bốn phương thức UC-01 vẫn giữ nguyên.
- `KhachHang`: sáu thuộc tính `MaKhachHang`, `MaTaiKhoan`, `HoTen`, `SoDienThoai`, `Email`, `TrangThai`; hiện thực `KiemTraTrungLienHe(string?, string): bool` và `TaoHoSo(int, string, string, string?): KhachHang` của mục 4.3.2. Nullable email phản ánh quyết định schema cho phép bỏ trống.
- BLL gọi các phương thức trên lớp; các phương thức đó gọi DAL qua hợp đồng kho. Constructor chỉ nhận phụ thuộc kỹ thuật, không thay đổi tham số các phương thức nghiệp vụ.

Các phương thức UC-03 đã được bổ sung ở bước tiếp theo và dùng lại chính lớp KhachHang, xem [ThongTinCaNhan.md](ThongTinCaNhan.md). UC-11 và UC-14 chưa triển khai. Không tự bổ sung thuộc tính vào lớp hoặc thay schema để tiện xử lý.

## Hợp đồng API và quy tắc

`POST http://127.0.0.1:5080/api/dang-ky`, JSON:

```json
{
  "tenDangNhap": "ten_tai_khoan_moi",
  "matKhau": "mat_khau_cua_ban",
  "xacNhanMatKhau": "mat_khau_cua_ban",
  "hoTen": "Nguyễn Văn An",
  "soDienThoai": "0901234567",
  "email": null
}
```

- Tên đăng nhập bắt buộc, tối đa 50 ký tự; họ tên bắt buộc, tối đa 100 ký tự. Bỏ khoảng trắng hai đầu trước khi lưu.
- Điện thoại bắt buộc theo schema: 9–14 chữ số, có thể có dấu `+` ở đầu, tổng không quá 15 ký tự.
- Email tùy chọn, tối đa 254 ký tự và đúng định dạng nếu nhập. Khoảng trắng hoặc chuỗi rỗng được lưu thành NULL; email đã nhập được trim và chuyển về chữ thường.
- Giữ mức tối thiểu 8 ký tự của form trước đó; không chấp nhận mật khẩu chỉ có khoảng trắng. Mật khẩu xác nhận phải khớp chính xác. Không trim mật khẩu, không lưu hoặc trả mật khẩu thô.
- Tên đăng nhập, điện thoại và email đã nhập phải duy nhất theo các UNIQUE hiện có. Nhiều khách được phép không có email.
- Luôn tạo `KHACH_HANG/ACTIVE`, hồ sơ `NORMAL`. Yêu cầu không có trường cấp quyền hoặc trạng thái; người gọi tự gửi thêm vai trò cũng không thay đổi quyền được cấp.

HTTP 201 trả `maTaiKhoan`, `maKhachHang`, `tenDangNhap`. HTTP 400 cho đầu vào không hợp lệ; 409 khi trùng tên/liên hệ; 503 khi truy cập SQL Server lỗi. Không trả giá trị băm hoặc mã truy cập; khách đăng nhập riêng qua UC-01 sau khi đăng ký thành công.

BLL kiểm tra trùng và băm bằng PasswordHasher IdentityV3 trước khi mở giao dịch. `TaoTaiKhoan` và `TaoHoSo` được gọi trong cùng giao dịch. Chỉ commit sau khi cả hai thành công; lỗi ở bước tạo hồ sơ phải rollback cả tài khoản. UNIQUE tại SQL Server tiếp tục bảo vệ khi hai đăng ký đồng thời vượt qua kiểm tra ban đầu; API chuyển lỗi trùng thành 409.

## Chạy và kiểm tra đúng phạm vi

Chạy API như [hướng dẫn đăng nhập](DangNhap.md), mở Web qua `FrontEnd/StartPreview.ps1`, vào `http://127.0.0.1:4173/Web/#register`. Form báo đang xử lý, chặn gửi lặp, giữ dữ liệu khi lỗi; thành công xóa mật khẩu khỏi form và chuyển về đăng nhập. Không sửa hồ sơ mẫu trong localStorage và không tự mở phiên.

Khi đổi trang hoặc quá 10 giây, trình duyệt ngừng chờ phản hồi. Việc hủy chờ không bảo đảm máy chủ chưa tạo tài khoản; nếu phản hồi chậm, thử đăng nhập trước khi gửi đăng ký lại.

Tại thư mục gốc, chạy riêng API UC-02:

```powershell
dotnet run --project BackEnd/KiemThu/UC02_DangKy/LoViSong.KiemThuDangKy.csproj
```

Chỉ kiểm tra Web UC-02 (cần Node, Playwright, Edge; có thể cấu hình `LOVISONG_PLAYWRIGHT` và `LOVISONG_BROWSER` như UC-01):

```powershell
dotnet run --project BackEnd/KiemThu/UC02_DangKy/LoViSong.KiemThuDangKy.csproj -- --web
```

Kết quả: BackEnd build 0 lỗi, 0 cảnh báo; **17 trường hợp API và 9 trường hợp Web tại 375 px đạt**. Có đối chiếu giá trị băm trong database, đăng nhập tài khoản vừa tạo, dữ liệu trùng, hai đăng ký cạnh tranh, và cố tình gây lỗi hồ sơ sau INSERT tài khoản để kiểm tra rollback thực sự. Tài khoản/hồ sơ thử có tiền tố ngẫu nhiên riêng và được dọn sau mỗi lần chạy. Không chạy lại các UC khác hoặc kiểm tra Windows Forms.

UC-01, UC-02 và [UC-03 hồ sơ/địa chỉ](ThongTinCaNhan.md) đã nối API. Hồ sơ hiển thị đúng khách hàng đang đăng nhập; đơn hàng và các nghiệp vụ khác chưa triển khai vẫn dùng dữ liệu minh họa.
