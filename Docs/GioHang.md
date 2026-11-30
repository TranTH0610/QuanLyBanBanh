# UC-07 — Giỏ hàng dùng bánh thật

Ngày 2026-11-29. Người dùng đồng ý nối thêm giỏ với bánh thật trong bước UC-04 để tránh trùng mã với dữ liệu mẫu. Đã triển khai xem, thêm, sửa số lượng và xóa mục qua API/SQL Server. Không thay schema 17 bảng/104 cột. Ngày 2026-11-30 đã nối đặt đơn thật [UC-06](DatBanh.md).

## Vị trí và lớp dùng lại

| Tầng | Thư mục/file |
|---|---|
| Domain | `BackEnd/Domain/KhachHang/UC07_GioHang` |
| DAL dùng chung | `BackEnd/DAL/Repositories/KhoGioHang.cs`, `KhoMucGioHang.cs` |
| BLL | `BackEnd/BLL/KhachHang/UC07_GioHang/DichVuGioHang.cs` |
| API | `BackEnd/API/Controllers/KhachHang/UC07_GioHang/DieuKhienGioHang.cs` |
| DTO | `BackEnd/Contracts/Requests/KhachHang/UC07_GioHang`, `Responses/KhachHang/UC07_GioHang` |
| Web | `FrontEnd/Web/KhachHang/UC07_GioHang` |
| Khách API | `FrontEnd/Web/ApiClients/KhachHang/UC07_GioHang/KhachGioHang.js` |

Theo sơ đồ lớp mục 4.3.10–4.3.11, thuộc tính và phương thức cùng file:

- `GioHang.cs`: `MaGioHang`, `MaKhachHang`, `ThoiDiemCapNhat`; `TimTheoKhach(int)`, `TinhTongTienTamTinh()`, `ThemBanh(int, int, decimal)`, `XoaBanh(int)`.
- `MucGioHang.cs`: `MaGioHang`, `MaBanh`, `SoLuong`, `DonGiaTamTinh`; `LayTheoGio(int)`, `TimMuc(int, int)`, `CapNhatSoLuong(int)`, `TinhTienDong()`.
- `IKhoGioHang` và `IKhoMucGioHang` là hợp đồng kỹ thuật kết nối DAL. Không phải phần phương thức bị tách khỏi hai lớp trên.

Dùng lại `KhachHang` của UC-02 và `Banh`, `DichVuXemBanh` của UC-04 để xác định chủ giỏ, thông tin bánh và khả dụng. Không sao chép lớp theo UC. `KhachHttpCoPhien.js` xử lý HTTP/xác thực chung cho UC-03 và UC-07; `HienThiAnhBanh.js` hiển thị ảnh chung cho UC-04 và giỏ.

## API và quy tắc

Tất cả đường dẫn dưới đây yêu cầu Bearer JWT vai trò `KHACH_HANG`. Chủ giỏ lấy từ `sub` của JWT và hồ sơ ACTIVE/NORMAL. Không nhận chủ giỏ, giá hoặc tổng tiền từ trình duyệt.

| Phương thức | Đường dẫn | Nội dung gửi |
|---|---|---|
| GET | `/api/khach-hang/gio-hang` | Không |
| POST | `/api/khach-hang/gio-hang/muc` | `maBanh`, `soLuong` thêm |
| PUT | `/api/khach-hang/gio-hang/muc/{maBanh}` | `soLuong` mới |
| DELETE | `/api/khach-hang/gio-hang/muc/{maBanh}` | Không |

Phản hồi thành công 200 trả danh sách mục, tổng số lượng và tổng tạm tính; `Cache-Control: no-store`. Lỗi dữ liệu 400, chưa xác thực 401, sai vai trò/hồ sơ bị khóa 403, mục không thuộc giỏ hoặc thiếu hồ sơ hoạt động 404, bánh không còn khả dụng/quá tồn 409, lỗi SQL 503.

- GET không tạo giỏ, sửa giá, xóa mục hoặc thay thời điểm cập nhật.
- Lần thêm đầu tạo GIO_HANG và mục trong cùng transaction, bên trong phương thức `ThemBanh`; không thêm phương thức tạo giỏ công khai ngoài sơ đồ.
- Khóa theo khách trước mỗi lần ghi để hai yêu cầu đồng thời không tạo hai giỏ hoặc cộng thiếu số lượng. Khi thêm, Domain kiểm tra **số đã có + số thêm** không vượt khả dụng; phép cộng dùng `long` để không tràn INT. DAL lưu số lượng cuối và kiểm tra lại điều kiện ghi.
- Chỉ thêm/sửa khi bánh `DANG_BAN`, danh mục `ACTIVE`, có tồn khả dụng. Lỗi không làm mất số lượng đã lưu. Hai khách có giỏ riêng.
- Thêm lấy đơn giá hiện hành từ BackEnd. Sửa số lượng giữ giá tạm tính trong giỏ. UC-06 kiểm tra lại giá và tồn trước tạo đơn.
- Giỏ không giữ, trừ hoặc hoàn tồn. Đưa bánh vào giỏ chưa bảo đảm bánh còn đến lúc đặt đơn.
- Bánh ngừng bán sau khi đã thêm vẫn nằm trong giỏ, có cảnh báo và xóa được. Không tự xóa mục khi xem.
- `GioHang.TinhTongTienTamTinh()` tính tổng từ `MucGioHang.TinhTienDong()` trên cùng danh sách vừa đọc để luôn khớp phản hồi. Không tính từ giá/tổng do FrontEnd gửi.

## Phân chia hành vi hướng đối tượng — cập nhật 2026-11-30

Giữ nguyên các thuộc tính và chữ ký phương thức nghiệp vụ công khai trong sơ đồ. Không thay schema hoặc giao diện. Constructor nhận thêm phụ thuộc kỹ thuật để đối tượng đọc từ DAL cũng thực hiện đầy đủ hành vi.

| Chức năng | Lớp chịu trách nhiệm | Nơi đọc mã |
|---|---|---|
| Xác định khách và mở giao dịch/khóa | BLL `DichVuGioHang.ThayDoiGio` | [DichVuGioHang.cs](../BackEnd/BLL/KhachHang/UC07_GioHang/DichVuGioHang.cs) |
| Tìm mục đã có, chuẩn bị mục mới và yêu cầu cộng số lượng | Domain `GioHang.ThemBanh` | [GioHang.cs](../BackEnd/Domain/KhachHang/UC07_GioHang/GioHang.cs) |
| Cộng số lượng, chống tràn, kiểm tra giá và khả dụng | Domain `MucGioHang.ThemSoLuong` và `KiemTraSoLuongKhaDung` | [MucGioHang.cs](../BackEnd/Domain/KhachHang/UC07_GioHang/MucGioHang.cs) |
| Sửa số lượng sau kiểm tra, giữ thuộc tính cũ khi ghi lỗi | Domain `MucGioHang.CapNhatSoLuong` | [MucGioHang.cs](../BackEnd/Domain/KhachHang/UC07_GioHang/MucGioHang.cs) |
| Tính tiền dòng và tổng | Domain `MucGioHang.TinhTienDong`, `GioHang.TinhTongTienTamTinh` | Hai file Domain ở trên |
| Xác nhận mục tồn tại trước khi xóa | Domain `GioHang.XoaBanh` | [GioHang.cs](../BackEnd/Domain/KhachHang/UC07_GioHang/GioHang.cs) |
| Lưu số lượng cuối, tạo dòng giỏ khi cần, kiểm tra điều kiện ghi | DAL `KhoGioHang.LuuMuc` | [KhoGioHang.cs](../BackEnd/DAL/Repositories/KhoGioHang.cs) |
| Ghi số lượng mới | DAL `KhoMucGioHang.CapNhatSoLuong` | [KhoMucGioHang.cs](../BackEnd/DAL/Repositories/KhoMucGioHang.cs) |

`ThemSoLuong`, `TaoMucChuaLuu`, `NhanCacMuc`, `GanGioHang` là các phương thức hỗ trợ `internal`, không phải phương thức nghiệp vụ công khai mới ngoài sơ đồ. Các phương thức hỗ trợ vẫn ở cùng file lớp. `KiemTraSoLuongKhaDung` là phương thức `private` dùng chung cho thêm/sửa trong `MucGioHang`.

Danh sách mục giữ riêng trong `GioHang` biểu diễn quan hệ giỏ–mục, không thêm thuộc tính công khai hoặc cột database. BLL gọi trực tiếp `MucGioHang.LayTheoGio`, truyền quan hệ cho giỏ qua `NhanCacMuc` nội bộ nhờ `InternalsVisibleTo` cho assembly `LoViSong.NghiepVu`, rồi gọi chính giỏ tính tổng. `LayCacMuc` là helper private. Danh sách chỉ dùng trong đối tượng hiện tại, được bỏ sau thêm và cập nhật trong bộ nhớ sau xóa thành công; không phải cache lâu dài. Mục chuẩn bị thêm là đối tượng riêng, nên lỗi lưu không làm thay số lượng/giá của mục đã đọc.

Các hàm tra cứu như `TimTheoKhach`, `TimMuc` vẫn chuyển yêu cầu xuống kho vì đó là công việc truy cập dữ liệu. Không kéo SQL vào Domain hoặc thêm xử lý không cần thiết để làm phương thức dài hơn.

## Cách xem

Chạy API và Web theo README. Mở `http://127.0.0.1:4173/Web/#menu`, đăng nhập khách rồi thêm bánh từ thẻ hoặc chi tiết. `#cart` hiển thị giỏ theo tài khoản; khách chưa đăng nhập được mời đăng nhập. Có thể nhập số lượng mới, bấm Cập nhật hoặc Xóa và xác nhận. Quay lại/Escape trong hộp xác nhận không xóa.

Bộ đếm trên thanh điều hướng lấy từ API và gắn với phiên trong bộ nhớ, không dùng `state.cart`, `state.products` hoặc localStorage. Đăng xuất/hết phiên xóa bộ đếm và hủy phản hồi chờ; JWT cũ trả 401 không được xóa phiên mới. Tải lại cả Web cần đăng nhập lại, sau đó giỏ vẫn được đọc từ database.

Giỏ hợp lệ có nút **Tiến hành đặt bánh** dẫn tới UC-06 thật; mục không hợp lệ cần điều chỉnh trước. Giỏ không giữ tồn; UC-06 mới giữ lượng trong transaction tạo đơn và dọn giỏ sau thành công. UC-08 đã nối đơn thật; giao hàng UC-09 đã nối API thật; xử lý đơn nhân viên UC-13 vẫn là mẫu. Ngày 2026-11-30 đã nhập 8 bánh từ bản gộp Web/Desktop theo yêu cầu người dùng; xem DatabaseSchema.md.

## Kiểm tra đúng phạm vi

```powershell
dotnet build BackEnd/KiemThu/UC07_GioHang/LoViSong.KiemThuGioHang.csproj --output BackEnd/KiemThu/UC07_GioHang/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC07_GioHang/obj/ChayKiemThu/LoViSong.KiemThuGioHang.dll
# Chỉ hành vi Domain, không cần cấu hình hoặc kết nối database:
dotnet BackEnd/KiemThu/UC07_GioHang/obj/ChayKiemThu/LoViSong.KiemThuGioHang.dll --domain
# Chỉ Web, cần Node/Playwright/Edge được cấu hình như UC-04:
dotnet BackEnd/KiemThu/UC07_GioHang/obj/ChayKiemThu/LoViSong.KiemThuGioHang.dll --web
```

Đạt **38 yêu cầu API** và **18 trường hợp Web**. Kiểm tra gồm giá/tổng thật, chủ giỏ, ba vai trò khác bị chặn, hồ sơ bị khóa, xem không tạo giỏ, cộng dồn, đầu vào sai, quá tồn giữ nguyên dữ liệu, hai lần thêm đồng thời, bánh ngừng bán, xác nhận/hủy xóa, hai tài khoản trên cùng trình duyệt, lỗi/thử lại, 401 cũ/mới, ảnh lỗi và chống chèn HTML. Kiểm tra bố cục 375/768/1440 px; kiểm tra đọc hồ sơ UC-03 đúng phần HTTP được dùng lại. Không chạy lại toàn bộ bộ kiểm tra dự án.

API kiểm tra dùng cổng riêng, khách và bánh tạm có tên ngẫu nhiên; dọn mục giỏ → giỏ → hồ sơ/tài khoản trước dọn bánh. Xác nhận lượng tồn và thời điểm tồn không đổi. Không reset database hoặc thay đổi tài khoản Admin có sẵn.

Sau chỉnh hướng đối tượng ngày 2026-11-30: build 0 lỗi/0 cảnh báo; **16 trường hợp Domain và 38 yêu cầu API giỏ đạt**. Kho giả lập chỉ đọc/lưu, không có SQL, cộng số lượng hoặc kiểm tra tồn, để xác nhận các quy tắc thực sự chạy trong Domain. Kiểm tra gồm cộng dồn, tổng nhiều mục, số lượng/giá sai, tràn số, thiếu tồn, bánh/danh mục ngừng, lỗi lưu giữ dữ liệu cũ và xóa mục. Không chạy lại Web hoặc các UC không sửa; kết quả 18 trường hợp Web phía trên là của lần triển khai 2026-11-29.

Sau sửa sequence ngày 2026-11-30: UC-07.1 BLL lấy mục trước tính tổng; UC-07.2/07.3 BLL gọi tính khả dụng trước thay đổi; UC-07.3 mục giỏ gọi giỏ tính tổng; UC-07.4 BLL tìm mục trước xóa rồi tính tổng. Domain vẫn tự kiểm tra, DAL giữ bảo vệ ghi đồng thời. Đạt 16 trường hợp Domain và 38 yêu cầu API giỏ; không chạy lại Web giỏ vì giao diện không đổi. Xem [DoiChieuSoDoTuanTu.md](DoiChieuSoDoTuanTu.md).
