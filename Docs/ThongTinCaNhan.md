# UC-03 — Thông tin cá nhân khách hàng

Bước 5, ngày 2026-11-29. Đã triển khai UC-03.1 xem hồ sơ và UC-03.2 cập nhật liên hệ, địa chỉ giao hàng của tài khoản khách đang đăng nhập. Không thay schema 17 bảng/104 cột, không thay đổi dữ liệu mẫu của các UC mua hàng chưa nối API.

## Quyết định đã được người dùng chấp thuận

Sơ đồ gốc mục 4.3.4 có lấy danh sách, sửa địa chỉ và đặt mặc định, nhưng thiếu tạo địa chỉ cho khách mới. Người dùng đã chọn **cho phép bổ sung phương thức tạo địa chỉ mới**. Phần bổ sung nằm trong chính lớp `DiaChiGiao`:

```csharp
public DiaChiGiao TaoDiaChi(
    int maKhachHang,
    string nguoiNhan,
    string soDienThoaiNhan,
    string diaChiDayDu)
```

Giữ nguyên sáu thuộc tính của lớp. Ba phương thức gốc `LayTheoKhach(int)`, `CapNhatDiaChi(string, string, string)`, `DatLamMacDinh()` cũng nằm trong cùng file. Địa chỉ đầu tiên được đặt mặc định; các địa chỉ tiếp theo chỉ đổi mặc định khi khách chọn. Không thêm cột, trigger, stored procedure hay phương thức xóa địa chỉ.

## Vị trí theo tác nhân và UC

| Thành phần | Vị trí |
|---|---|
| Lớp khách hàng dùng lại | `BackEnd/Domain/KhachHang/UC02_DangKy/KhachHang.cs` |
| Lớp địa chỉ và hợp đồng kho | `BackEnd/Domain/KhachHang/UC03_ThongTinCaNhan/DiaChiGiao.cs`, `IKhoDiaChiGiao.cs` |
| DAL dùng chung | `BackEnd/DAL/Repositories/KhoKhachHang.cs`, `KhoDiaChiGiao.cs` |
| Điều phối và kết quả | `BackEnd/BLL/KhachHang/UC03_ThongTinCaNhan` |
| Controller | `BackEnd/API/Controllers/KhachHang/UC03_ThongTinCaNhan/DieuKhienThongTinCaNhan.cs` |
| DTO yêu cầu, phản hồi | `BackEnd/Contracts/Requests/KhachHang/UC03_ThongTinCaNhan`, `BackEnd/Contracts/Responses/KhachHang/UC03_ThongTinCaNhan` |
| Liên hệ và validation dùng chung UC-02/UC-03 | `BackEnd/Contracts/Requests/KhachHang/DungChung/ThongTinLienHeKhachHang.cs` |
| Form và xử lý Web | `FrontEnd/Web/KhachHang/UC03_ThongTinCaNhan` |
| Khách API | `FrontEnd/Web/ApiClients/KhachHang/UC03_ThongTinCaNhan/KhachThongTinCaNhan.js` |
| HTTP dùng chung | `FrontEnd/Web/ApiClients/DungChung/KhachHttp.js` |
| Kiểm tra API, dữ liệu tạm | `BackEnd/KiemThu/UC03_ThongTinCaNhan` |
| Kiểm tra giao diện | `FrontEnd/Web/KiemThu/UC03_ThongTinCaNhan/KiemTraThongTinCaNhan.cjs` |

`KhachHang.cs` giữ sáu thuộc tính và bổ sung đúng hai phương thức mục 4.3.2: `TimTheoTaiKhoan(int): KhachHang?`, `CapNhatLienHe(string, string, string?): void`. Không tạo bản `KhachHang.cs` thứ hai trong UC-03. Thuộc tính và phương thức vẫn chung một file. Email nullable theo schema đã chốt.

UC-02 và UC-03 cùng kế thừa DTO liên hệ dùng chung để không sao chép quy tắc tên, điện thoại, email. Đây là tái sử dụng cấu trúc liên hệ; UC-03 không kế thừa nghiệp vụ đăng ký hoặc đăng nhập.

## API và bảo vệ dữ liệu

Mọi đường dẫn bên dưới yêu cầu `Authorization: Bearer <maTruyCap>` với phiên hợp lệ và vai trò `KHACH_HANG`.

| Phương thức | Đường dẫn | Nội dung |
|---|---|---|
| GET | `/api/khach-hang/thong-tin-ca-nhan` | Hồ sơ và danh sách địa chỉ của chủ phiên |
| PUT | `/api/khach-hang/thong-tin-ca-nhan` | Lưu liên hệ và `diaChi` đang chọn trong cùng giao dịch |
| POST | `/api/khach-hang/thong-tin-ca-nhan/dia-chi` | Tạo địa chỉ mới |
| PUT | `/api/khach-hang/thong-tin-ca-nhan/dia-chi/{maDiaChi}` | Sửa địa chỉ đã lưu; có thể đặt làm mặc định |

Body lưu địa chỉ gồm `nguoiNhan`, `soDienThoaiNhan`, `diaChiDayDu`, `datLamMacDinh` (bool). Response thành công là hồ sơ mới nhất gồm `maKhachHang`, `hoTen`, `soDienThoai`, `email`, `cacDiaChi`. Mỗi địa chỉ có mã, người nhận, điện thoại, nội dung và cờ mặc định. Thêm địa chỉ trả 201; các thao tác khác trả 200. Response có `Cache-Control: no-store`.

- Mã tài khoản chỉ lấy từ claim `sub` của JWT đã xác thực, không nhận quyền sở hữu từ body/query.
- Chỉ đọc hồ sơ gắn tài khoản ACTIVE và vai trò khách hàng; hồ sơ BLOCKED bị từ chối. Không trả thông tin tài khoản, mật khẩu hoặc giá trị băm.
- Địa chỉ cần sửa phải nằm trong danh sách thuộc khách hiện tại; DAL tiếp tục ràng buộc cả mã địa chỉ và mã chủ sở hữu khi ghi.
- Tên bắt buộc tối đa 100 ký tự. Điện thoại 9–14 chữ số, có thể bắt đầu bằng `+`. Email tùy chọn, tối đa 254 ký tự, trim và chuyển về chữ thường; bỏ trống lưu NULL. Địa chỉ bắt buộc tối đa 300 ký tự.
- UNIQUE tại SQL Server ngăn trùng điện thoại/email giữa khách. Giữ nguyên liên hệ của chính mình vẫn được phép, không dùng kiểm tra trùng UC-02 để vô tình từ chối bản ghi hiện tại.
- Mỗi lần ghi dùng giao dịch; thay địa chỉ mặc định giữ khóa trên cùng hồ sơ đến khi commit, bảo đảm hai yêu cầu đồng thời không tạo hai mặc định.
- Không có câu lệnh sửa DON_HANG hoặc snapshot đơn cũ. Kiểm tra có đơn cũ riêng để xác minh điều này.

HTTP lỗi: 400 đầu vào không hợp lệ, 401 phiên thiếu/sai/hết hạn, 403 sai vai trò hoặc hồ sơ bị khóa, 404 hồ sơ không khả dụng hoặc địa chỉ không thuộc khách hiện tại, 409 liên hệ trùng hoặc dữ liệu đã thay đổi, 503 lỗi SQL. Lỗi ghi không làm cập nhật dữ liệu một phần; giao diện giữ phần nhập để người dùng sửa.

## Giao diện và cách thử

1. Chạy SQL Server Docker, API và Web như các bước trước. Nếu API cũ đang mở, khởi động lại sau khi build mã mới.
2. Đăng nhập tài khoản khách hàng. Chọn tên tài khoản hoặc vào `http://127.0.0.1:4173/Web/#profile`.
3. Hồ sơ hiển thị dữ liệu thật đã đăng ký, không dùng khách Nguyễn An Nhiên hoặc địa chỉ mẫu.
4. Sửa liên hệ và địa chỉ đang chọn, bấm Lưu hồ sơ và địa chỉ, rời rồi quay lại hồ sơ để kiểm tra dữ liệu đã lưu. Nhập điện thoại/email của khách khác để kiểm tra báo trùng và giữ dữ liệu cũ tại database.
5. Thêm địa chỉ đầu tiên, thêm địa chỉ thứ hai, sửa và chọn mặc định; chỉ một địa chỉ có nhãn Mặc định.

Form có trạng thái tải/lưu, khóa nút khi chờ, nút thử lại khi tải lỗi và thông báo lỗi tại form. Phản hồi 401 làm quay về đăng nhập. Rời trang xóa hồ sơ trong bộ nhớ và hủy chờ phản hồi, tránh lẫn dữ liệu giữa hai tài khoản. Không lưu hồ sơ thật vào localStorage. Hủy chờ không khẳng định máy chủ chưa lưu; nếu phản hồi chậm, tải lại hồ sơ để kiểm tra kết quả.

Các màn hình đơn hàng/checkout hiện vẫn dùng dữ liệu minh họa và chưa lấy địa chỉ thật này để tạo đơn; phần đó thuộc UC tương ứng. Không sửa các UC đó trong bước này.

## Kiểm tra đúng phạm vi

Chạy tại thư mục gốc. Có thể build riêng sang thư mục tạm để không ghi đè API người dùng đang mở:

```powershell
dotnet build BackEnd/KiemThu/UC03_ThongTinCaNhan/LoViSong.KiemThuThongTinCaNhan.csproj --output BackEnd/KiemThu/UC03_ThongTinCaNhan/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC03_ThongTinCaNhan/obj/ChayKiemThu/LoViSong.KiemThuThongTinCaNhan.dll
```

Chỉ kiểm tra Web UC-03 (Node, Playwright, Edge; cấu hình `LOVISONG_PLAYWRIGHT`/`LOVISONG_BROWSER` như UC-02):

```powershell
dotnet BackEnd/KiemThu/UC03_ThongTinCaNhan/obj/ChayKiemThu/LoViSong.KiemThuThongTinCaNhan.dll --web
```

Khách HTTP dùng chung đã thêm GET/PUT và Authorization, nên kiểm tra đúng module đó:

```powershell
node --test FrontEnd/Web/KiemThu/DungChung/KiemTraKhachHttp.mjs
```

Kết quả ngày 2026-11-29: build BackEnd 0 lỗi/0 cảnh báo; **33 trường hợp API, 12 trường hợp Web (375/1440 px), 11 kiểm tra HTTP dùng chung đều đạt**. Không chạy lại toàn bộ UC-01, UC-02, Windows Forms hoặc bộ kiểm tra schema. Hai tài khoản, địa chỉ và đơn thử có tiền tố ngẫu nhiên riêng được dọn sau mỗi lần chạy; không đụng tài khoản Admin hoặc dữ liệu thật của người dùng.

## Cập nhật theo Sequence Diagram ngày 2026-11-30

UC-03.2 gọi `TimTheoTaiKhoan` → `LayTheoKhach` → xác minh quyền → `CapNhatLienHe` → `CapNhatDiaChi` trong một transaction. Web chọn một địa chỉ đã lưu ngay trên form hồ sơ và gửi một PUT; nút Chỉnh sửa trên thẻ địa chỉ chuyển tới form chung. Vẫn thêm địa chỉ mới bằng POST đã được duyệt. Khách chưa có địa chỉ được lưu liên hệ và thêm địa chỉ đầu tiên sau đó. Đường PUT địa chỉ cũ dùng lại luồng chung với liên hệ hiện tại.

DTO `YeuCauCapNhatHoSo` nhận thêm `diaChi` tùy chọn gồm `maDiaChi`, `nguoiNhan`, `soDienThoaiNhan`, `diaChiDayDu`, `datLamMacDinh`. Các validation địa chỉ cũ được dùng lại qua kế thừa. Địa chỉ sai chủ bị chặn trước ghi; lỗi ghi địa chỉ rollback cả liên hệ. Snapshot đơn giữ nguyên.

Chỉ kiểm tra thay đổi lưu chung bằng `LoViSong.KiemThuThongTinCaNhan.dll --sequence`; kiểm tra form bị ảnh hưởng bằng `--web`. Bảng đối chiếu và quyết định người dùng nằm tại [DoiChieuSoDoTuanTu.md](DoiChieuSoDoTuanTu.md).

Kết quả sửa sequence: 10 yêu cầu API lưu chung, kiểm tra thứ tự/rollback SQL và 12 trường hợp Web UC-03 đạt; build không lỗi/cảnh báo. Không chạy lại bộ kiểm tra API UC-03 đầy đủ.
