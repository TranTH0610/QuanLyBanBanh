# UC-06 — Đặt bánh trực tuyến và UC-06.1 — Kiểm tra, giữ bánh

Hoàn thành ngày 2026-11-30. Đọc đặc tả UC-06/06.1, sơ đồ lớp mục 4.3.8, 4.3.10–4.3.13 và trực tiếp hình sequence 3.26–3.27 trong `C6_Nhom07_Da_chinh_sua.docx`. Khách dùng Web, thanh toán tiền mặt COD khi nhận bánh. Không thu tiền khi tạo đơn.

Người dùng đã chốt **phí giao cố định 25.000 đồng mỗi đơn**, tính tại BackEnd. Cấu hình `DatBanh:PhiGiaoHang` trong `BackEnd/API/appsettings.json`; không nhận phí, tổng, vai trò hoặc chủ đơn do trình duyệt tự gán. Không thay 17 bảng/104 cột.

## File và trách nhiệm

| Tầng | Vị trí |
|---|---|
| Domain đơn và chi tiết | [DonHang.cs](../BackEnd/Domain/KhachHang/UC06_DatBanh/DonHang.cs), [ChiTietDon.cs](../BackEnd/Domain/KhachHang/UC06_DatBanh/ChiTietDon.cs), hợp đồng kho cùng thư mục |
| Domain tồn dùng lại | [TonBanh.cs](../BackEnd/Domain/KhachHang/UC04_XemBanh/TonBanh.cs), bổ sung `GiuSoLuong(int): bool` cùng file |
| DAL dùng chung | [KhoDonHang.cs](../BackEnd/DAL/Repositories/KhoDonHang.cs), [KhoChiTietDon.cs](../BackEnd/DAL/Repositories/KhoChiTietDon.cs), [KhoTonBanh.cs](../BackEnd/DAL/Repositories/KhoTonBanh.cs) |
| Control UC-06 | [DichVuDatBanh.cs](../BackEnd/BLL/KhachHang/UC06_DatBanh/DichVuDatBanh.cs) |
| Control UC-06.1 | [DichVuKiemTraVaGiuBanh.cs](../BackEnd/BLL/KhachHang/UC06_DatBanh/DichVuKiemTraVaGiuBanh.cs) |
| Mã xác nhận xem trước | `IBaoVeXacNhanDatBanh`, `ThongTinXacNhanDatBanh` trong BLL UC-06; [BaoVeXacNhanDatBanh.cs](../BackEnd/API/Authorization/BaoVeXacNhanDatBanh.cs) |
| Controller | [DieuKhienDatBanh.cs](../BackEnd/API/Controllers/KhachHang/UC06_DatBanh/DieuKhienDatBanh.cs) |
| DTO | `BackEnd/Contracts/Requests/KhachHang/UC06_DatBanh`, `Responses/KhachHang/UC06_DatBanh` |
| API client | [KhachDatBanh.js](../FrontEnd/Web/ApiClients/KhachHang/UC06_DatBanh/KhachDatBanh.js) |
| Web | [GiaoDienDatBanh.js](../FrontEnd/Web/KhachHang/UC06_DatBanh/GiaoDienDatBanh.js), [XuLyDatBanh.js](../FrontEnd/Web/KhachHang/UC06_DatBanh/XuLyDatBanh.js) |
| Kiểm tra | `BackEnd/KiemThu/UC06_DatBanh`, `FrontEnd/Web/KiemThu/UC06_DatBanh` |

Giữ thuộc tính và phương thức của một lớp cùng file. `DonHang` có 11 thuộc tính đúng sơ đồ, triển khai ba phương thức UC-06 `KiemTraThongTinGiao`, `TaoDon`, `TinhTongCOD`. `ChiTietDon` có sáu thuộc tính, triển khai `TaoChiTiet`, `TinhThanhTien`. `TonBanh` giữ bốn thuộc tính và bổ sung `GiuSoLuong`. Các phương thức thuộc UC sau chưa được tạo giả hoặc báo hoàn thành. Các lớp Banh, GioHang, MucGioHang, KhachHang, DiaChiGiao được tham chiếu lại, không sao chép sang UC-06.

`DonHang` tự kiểm tra thông tin giao và tính tổng; `ChiTietDon` tự tính tiền dòng, kiểm tra số lượng/giá/giới hạn tiền; `TonBanh` tự kiểm tra giữ lượng và chỉ đổi thuộc tính sau lệnh ghi thành công. BLL phối hợp transaction và gọi đúng các lớp trong sequence. `NhanChiTiet` là helper nội bộ biểu diễn quan hệ đơn–chi tiết, không phải thuộc tính công khai/cột mới.

## Đối chiếu sequence

### Hình 3.26 — UC-06

1. BLL xác định khách từ JWT và khóa cùng khách trong transaction để tuần tự hóa thay đổi giỏ/đặt đơn.
2. `GioHang.TimTheoKhach` → `MucGioHang.LayTheoGio`.
3. `DonHang.KiemTraThongTinGiao`; giỏ phải có mục, thông tin giao hợp lệ.
4. Gọi control UC-06.1 để kiểm tra và `TonBanh.GiuSoLuong` cho tất cả bánh.
5. `DonHang.TaoDon`: trạng thái `CHO_XAC_NHAN`, snapshot người nhận/điện thoại/địa chỉ/ghi chú.
6. `ChiTietDon.TaoChiTiet` cho từng dòng: snapshot tên/giá hiện hành, số lượng và thành tiền.
7. `DonHang.TinhTongCOD`: tổng tiền các chi tiết cộng phí giao, ghi tổng cuối.
8. Bước kỹ thuật sau cùng: ghi một LICH_SU_DON khởi tạo (trạng thái từ NULL, đến CHO_XAC_NHAN, tài khoản khách thực hiện), dọn mục giỏ, commit rồi trả mã đơn. Không tạo phiếu thu COD hoặc chốt bán.

### Hình 3.27 — UC-06.1

- BLL xử lý theo mã bánh tăng dần để các giao dịch cạnh tranh lấy khóa cùng thứ tự.
- `Banh.TimTheoMa` → kiểm tra trạng thái/danh mục → `TonBanh.TinhSoKhaDung` cho **toàn bộ** danh sách.
- Tất cả hợp lệ và giá/giỏ vẫn đúng lần xem trước mới lần lượt gọi `TonBanh.GiuSoLuong`.
- SQL giữ lượng có điều kiện và kiểm tra trạng thái tại lúc ghi. Không giảm `so_luong_hien_co`, chỉ tăng `so_luong_dang_giu`.
- Thiếu một bánh, lỗi giữ hoặc lỗi lưu bất kỳ phần nào: transaction rollback cả tồn, đơn, chi tiết, lịch sử và thay đổi giỏ. Không giữ một phần.

Các bước khóa và kiểm tra mã xác nhận là chi tiết triển khai bổ sung, không thay thứ tự thông điệp nghiệp vụ. Việc ghi lịch sử khởi tạo đặt tại DAL trong phần hoàn tất, chưa triển khai các phương thức chuyển trạng thái của UC khác.

## API

Tất cả yêu cầu Bearer JWT vai trò `KHACH_HANG`; hồ sơ phải ACTIVE/NORMAL, quyền sở hữu từ `sub`, không từ body.

| Phương thức | Đường dẫn | Mục đích |
|---|---|---|
| GET | `/api/khach-hang/dat-banh/xem-truoc` | Giá hiện hành, số lượng từ giỏ, phí giao, tổng COD và `maXacNhan`; chỉ đọc |
| POST | `/api/khach-hang/dat-banh` | Xác nhận giao hàng, giữ tồn và lưu đơn nguyên tử; trả 201 cùng mã/kết quả đơn |
| GET | `/api/khach-hang/dat-banh/ket-qua/{maDon}` | Đọc lại trang xác nhận đơn của chính khách, không phải danh sách/hủy đơn UC-08 |

Body POST:

```json
{
  "maXacNhan": "giá trị do API xem-trước trả về",
  "nguoiNhan": "Tên người nhận",
  "soDienThoaiNhan": "0900000000",
  "diaChiDayDu": "Địa chỉ giao hàng",
  "ghiChu": "Ghi chú tùy chọn"
}
```

Đầu vào sai trả 400; thiếu phiên 401; sai vai trò/hồ sơ bị khóa 403; kết quả không thuộc chủ phiên 404; giỏ rỗng, hết hàng, đổi giá/giỏ hoặc xác nhận sai/hết hạn 409; lỗi SQL 503. Phản hồi thành công không cache.

### Giá đổi và chống tạo lặp

Lần xem trước tạo dữ liệu kỹ thuật có chữ ký HMAC mục đích riêng UC-06, gồm chủ phiên, mã đơn ngẫu nhiên, dấu vết tên/giá/lượng, phí và hạn 20 phút. Không thêm bảng/cột hoặc lưu giỏ thật vào localStorage. Nội dung có thể đọc bởi trình duyệt nhưng không thể tự sửa hợp lệ; không phải JWT đăng nhập.

Khi xác nhận, BackEnd đọc lại giỏ/giá trong transaction. Giỏ hoặc giá đổi thì chưa giữ/tạo, yêu cầu xem và xác nhận lại. Web cập nhật phần tổng, giữ thông tin người nhận và không tự gửi đơn lần nữa.

Cùng mã xác nhận gửi lặp/đồng thời chỉ trả cùng đơn đã tạo, không giữ thêm tồn. Mã duy nhất dùng cột `ma_don` đã có, ràng buộc UNIQUE và khóa cùng khách. Gửi lại với người nhận/địa chỉ/ghi chú khác bị từ chối. Khi mất phản hồi sau commit, Web giữ cùng mã xác nhận để thử lại; không tạo mã mới cho lỗi mạng chưa biết kết quả. Token hết hạn cần xem lại. Sau thành công giỏ được dọn, lần xác nhận khác không thể đặt lại các mục đã hết khỏi giỏ.

## Giao diện và cách thử

1. Mở Web, đăng nhập khách và thêm bánh thật vào giỏ.
2. Trong giỏ hợp lệ, bấm **Tiến hành đặt bánh**. Giỏ có cảnh báo yêu cầu điều chỉnh trước.
3. Xem giá mới nhất, phí 25.000đ và tổng COD; chọn địa chỉ đã lưu hoặc nhập địa chỉ khác cho đơn này. Không tự sửa hồ sơ/địa chỉ đã lưu.
4. Bấm **Xác nhận đặt bánh**. Khi chờ, khóa nút để tránh gửi lặp; lỗi vẫn giữ các trường đã nhập.
5. Thành công chuyển tới `#checkout?maDon=...`, hiển thị mã, trạng thái, snapshot và COD. Bộ đếm giỏ được đọc lại từ API. Trang xác nhận có thể đọc lại khi còn phiên hợp lệ và có liên kết Theo dõi đơn hàng UC-08.

Phiên Web chỉ giữ trong bộ nhớ như UC-01. Tải lại toàn bộ trang sẽ cần đăng nhập lại; sau đăng nhập tự trở về URL xác nhận đúng mã đơn. UC-08 đã nối danh sách/chi tiết/hủy đơn thật; trang xác nhận UC-06 có liên kết theo dõi. Giao hàng UC-09 đã nối API thật; xử lý đơn của nhân viên UC-13 còn là mẫu.

Ngày 2026-11-30 đã nhập 8 bánh và 8 đơn cũ từ bản gộp Web/Desktop theo yêu cầu người dùng; quy tắc nhập và công cụ nằm trong DatabaseSchema.md. Dữ liệu kiểm tra UC vẫn được tạo/dọn riêng.

## Kiểm tra đúng phạm vi

```powershell
dotnet build BackEnd/KiemThu/UC06_DatBanh/LoViSong.KiemThuDatBanh.csproj --output BackEnd/KiemThu/UC06_DatBanh/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC06_DatBanh/obj/ChayKiemThu/LoViSong.KiemThuDatBanh.dll
# Chỉ Web, cần Node/Playwright/Edge được cấu hình như các UC trước:
dotnet BackEnd/KiemThu/UC06_DatBanh/obj/ChayKiemThu/LoViSong.KiemThuDatBanh.dll --web
```

Đạt **41 yêu cầu HTTP UC-06 và 13 trường hợp Web**, build 0 lỗi/0 cảnh báo. Kiểm tra API: vai trò/chủ sở hữu, giỏ trống, tiền do máy chủ tính, giữ lượng, gửi lặp và cùng mã đồng thời, giá/giỏ thay đổi, một bánh thiếu/ngừng, hai khách tranh lượng cuối, snapshot, lịch sử và rollback khi lỗi chi tiết thứ hai. Kho theo dõi vẫn dùng SQL Server thật, ghi nhận đúng thứ tự đọc tồn → giữ tất cả → tạo đơn → chi tiết → tổng → hoàn tất.

Kiểm tra Web: đăng nhập/giỏ thật, trường bắt buộc, chọn địa chỉ, giá/phí, 375/768/1440 px, chặn submit lặp, lỗi giá giữ dữ liệu và yêu cầu xác nhận lại, mất phản hồi sau commit rồi thử lại đúng đơn, tải lại xác nhận và chặn khách khác, escape tên/ghi chú chứa HTML. Chỉ kiểm tra các điểm nối giỏ/hồ sơ bị ảnh hưởng, không chạy lại toàn bộ dự án.

Dữ liệu có tiền tố riêng, dọn lịch sử → chi tiết → đơn → giỏ → hồ sơ/tài khoản trước bánh; không xóa/reset dữ liệu người dùng. Không có bảng/cột mới.
