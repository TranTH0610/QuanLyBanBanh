# Đối chiếu nhóm UC và giao diện

| UC | Chức năng | Vị trí giao diện |
|---|---|---|
| UC-01 | Đăng nhập | Web/DungChung/UC01_DangNhap; Desktop/DangNhap/UC01_DangNhap |
| UC-02 | Đăng ký | Web/KhachHang/UC02_DangKy |
| UC-03 | Thông tin cá nhân | Web/KhachHang/UC03_ThongTinCaNhan |
| UC-04 | Danh sách và chi tiết bánh | Web/KhachHang/UC04_XemBanh |
| UC-05 | Tìm kiếm và lọc bánh | Web/KhachHang/UC05_TimKiemBanh; tích hợp màn hình menu UC-04, đã nối API |
| UC-06 | Đặt bánh | Web/KhachHang/UC06_DatBanh |
| UC-06.1 | Kiểm tra và giữ bánh | BackEnd; không có màn hình riêng |
| UC-07 | Giỏ hàng | Web/KhachHang/UC07_GioHang |
| UC-08 | Theo dõi và hủy đơn | Web/KhachHang/UC08_TheoDoiVaHuyDon |
| UC-09 | Kết quả giao hàng | Web/NguoiGiaoHang/UC09_KetQuaGiaoHang |
| UC-10.1 | Tra cứu COD | Web/NoiBoDungChung/UC10_1_TraCuuCOD; Desktop/Admin/UC10_DoiSoatCOD |
| UC-10.2 | Bàn giao COD | Web/NhanVien/UC10_2_BanGiaoCOD |
| UC-10.3 | Xử lý chênh lệch COD | Desktop/Admin/UC10_DoiSoatCOD |
| UC-11 | Quản lý nhân viên | Desktop/Admin/UC11_QuanLyNhanVien |
| UC-12 | Báo cáo thống kê | Desktop/Admin/UC12_BaoCaoThongKe |
| UC-13 | Quản lý đơn hàng | Web/NhanVien/UC13_QuanLyDonHang |
| UC-14.1 | Tra cứu khách hàng | Web/NhanVien/UC14_QuanLyKhachHang; Desktop/Admin/UC14_QuanLyKhachHang |
| UC-14.2 | Khóa hoặc mở tài khoản khách | Desktop/Admin/UC14_QuanLyKhachHang |
| UC-15.1–15.3 | Thêm, sửa bánh và điều chỉnh tồn | Desktop/Admin/UC15_QuanLyBanh |
| UC-15.4 | Tra cứu tồn | Web/NhanVien/UC15_QuanLyBanh |

Các đường dẫn Web và Desktop trong bảng nằm dưới `FrontEnd/`. Chức năng xuất hiện trên cả hai nền tảng có giao diện riêng nhưng gọi chung BackEnd API. Không mặc định cấp quyền của nhân viên cho Admin nếu UC không quy định.

## BackEnd UC-01 đã triển khai

| Thành phần | Thư mục |
|---|---|
| Controller dùng chung | `BackEnd/API/Controllers/DungChung/UC01_DangNhap` |
| Điều phối nghiệp vụ | `BackEnd/BLL/DungChung/UC01_DangNhap` |
| DTO yêu cầu | `BackEnd/Contracts/Requests/DungChung/UC01_DangNhap` |
| DTO phản hồi | `BackEnd/Contracts/Responses/DungChung/UC01_DangNhap` |
| Kiểm tra UC-01 | `BackEnd/KiemThu/UC01_DangNhap` |

`TaiKhoan.cs` giữ thuộc tính và phương thức của lớp trong `BackEnd/Domain`; DAL truy cập SQL nằm tại `BackEnd/DAL/Repositories`. Các lớp này dùng chung, không nhân bản vào thư mục từng UC. Cấu hình và thành phần bảo mật dùng chung nằm trong API. Xem [chi tiết UC-01](DangNhap.md).

## BackEnd và Web UC-02 đã triển khai

Domain nằm ở `BackEnd/Domain/KhachHang/UC02_DangKy` và dùng lại `TaiKhoan` tại `BackEnd/Domain/DungChung/UC01_DangNhap`. API, BLL, Contracts và Web đặt trong nhóm `KhachHang/UC02_DangKy` của từng tầng. Xem [chi tiết UC-02](DangKy.md) về file, chữ ký phương thức và giao dịch tài khoản–hồ sơ.

## UC-03 đã triển khai

API, BLL, Contracts, Web và khách API đặt trong `KhachHang/UC03_ThongTinCaNhan` của từng tầng. Domain dùng lại `KhachHang` tại UC-02, đặt lớp `DiaChiGiao` mới trong UC-03. Thuộc tính và phương thức giữ chung file lớp. Xem [ThongTinCaNhan.md](ThongTinCaNhan.md) về phương thức tạo địa chỉ được chấp thuận bổ sung, kiểm tra chủ sở hữu, và kết quả kiểm tra.

## UC-04 đã triển khai

Domain, BLL, API, Contracts/Responses, Web và ApiClients đặt trong `KhachHang/UC04_XemBanh` của từng tầng. API công khai chỉ đọc danh sách/chi tiết; dùng các lớp Banh, DanhMucBanh, TonBanh đúng sơ đồ, không thay dữ liệu hoặc nối giỏ hàng mẫu. Xem [XemBanh.md](XemBanh.md).

## UC-07 đã nối bánh thật theo lựa chọn người dùng

Domain, BLL, API, Contracts, Web và ApiClients đặt trong `KhachHang/UC07_GioHang` của từng tầng. `GioHang` và `MucGioHang` giữ thuộc tính/phương thức chung file đúng sơ đồ. Dùng lại `KhachHang` UC-02 và bánh UC-04; DAL dùng chung. Xem/thêm/sửa/xóa giỏ thật theo JWT khách hàng, không giữ tồn. Giỏ hợp lệ đã nối [UC-06](DatBanh.md). Xem [GioHang.md](GioHang.md).

## UC-06 và UC-06.1 đã triển khai

Các tầng Domain, BLL, API, Contracts, Web, ApiClients và kiểm tra đặt theo `KhachHang/UC06_DatBanh`. Domain chứa `DonHang` và `ChiTietDon`; UC-06.1 dùng lại `Banh`, `TonBanh` của UC-04, bổ sung `GiuSoLuong` ngay trong `TonBanh.cs`. DAL dùng chung `KhoDonHang`, `KhoChiTietDon`, `KhoTonBanh`. Đối chiếu hình 3.26–3.27: đọc giỏ → kiểm tra giao → kiểm tra/giữ tất cả → tạo đơn → chi tiết → tổng COD. Xem [DatBanh.md](DatBanh.md).

## UC-05 đã triển khai

API, BLL, Contracts/Requests, Web và ApiClients nằm trong `KhachHang/UC05_TimKiemBanh` của từng tầng. Domain bổ sung hai phương thức ngay trong Banh.cs thuộc UC-04, DAL dùng lại KhoBanh. Tìm tên/lọc danh mục tại BackEnd, kết hợp hai điều kiện và dùng lại phản hồi/thẻ bánh UC-04; xem [TimKiemBanh.md](TimKiemBanh.md).

## Đối chiếu sequence bắt buộc

Đã sửa thứ tự/bên gọi UC-03.2, UC-05 và UC-07 theo các hình sequence. Bảng ánh xạ từng UC, ngoại lệ đã được chốt và kiểm tra nằm tại [DoiChieuSoDoTuanTu.md](DoiChieuSoDoTuanTu.md). Quy tắc áp dụng UC tiếp theo được lưu trong AGENTS.md.

## Chuẩn bị tích hợp UC-08 với các UC liên quan

Ngày 2026-11-30: đã triển khai UC-08.1 theo dõi và UC-08.2 hủy đơn. Đã đọc đặc tả, mục lớp 4.3.8, 4.3.12–4.3.14 và trực tiếp hình sequence 3.32–3.33. Bảng dưới ghi điểm tích hợp; UC-09 đã hoàn thành ở mục bên dưới, UC-13/UC-14 chưa triển khai.

| UC liên quan | Thành phần dùng chung theo tài liệu | Điểm tích hợp cần giữ |
|---|---|---|
| UC-01 đăng nhập | Tài khoản và hồ sơ khách đã có | Chủ đơn lấy từ phiên được BackEnd xác thực; không nhận mã khách tùy ý từ Web. |
| UC-06/06.1 đặt bánh, giữ tồn | `DonHang`, `ChiTietDon` tại Domain/KhachHang/UC06_DatBanh; `TonBanh` tại UC04_XemBanh | UC-08 đọc cùng đơn và snapshot đã tạo. Hủy chỉ giải phóng lượng đang giữ; không tăng tồn hiện có, không xóa chi tiết hoặc lịch sử. |
| UC-13.1/13.2 xử lý đơn | `ChiTietDon.LayTheoDon(int)`, `TonBanh.HoanSoLuong(int)`, `LichSuDon.GhiChuyenTrangThai(...)` | Nhân viên xác nhận và khách hủy phải kiểm tra trạng thái ngay lúc ghi. Chỉ một thao tác được đổi đơn từ CHO_XAC_NHAN; không hoàn lượng hai lần. Từ chối dùng TU_CHOI theo quyết định schema đã chốt. |
| UC-13.3–13.5 chuẩn bị, bàn giao, xử lý giao thất bại | Cùng `DonHang` và `LichSuDon` | Các UC sau ghi trạng thái/lịch sử vào cùng dữ liệu; UC-08 đọc lại để hiển thị. Không tạo lớp DonHang riêng theo tác nhân. |
| UC-09 kết quả giao | Cùng `DonHang`, `TonBanh`, `LichSuDon` | Giao thành công mới chốt bán/thu COD trong nghiệp vụ UC-09. UC-08 hiển thị kết quả đã lưu; không tự hoàn thành đơn hoặc thu tiền. |
| UC-14.1 tra cứu khách | `DonHang.LayTheoKhach(int)` đã có trong sơ đồ lớp | Dùng chung truy vấn đơn theo khách, giới hạn quyền tại BLL của mỗi tác nhân. Sơ đồ ghi phương thức này cho UC-14.1; đặc tả UC-08 cũng cần danh sách, nên dùng lại chữ ký đã có thay vì thêm phương thức Domain khác. |

Phương thức Domain cần cho UC-08 đều đã có trong tài liệu:

- `DonHang.TimTheoMaVaKhach(string, int)`, `LayTheoKhach(int)`, `HuyDon(string)` bổ sung trong chính DonHang.cs đang có.
- `ChiTietDon.LayTheoDon(int)` bổ sung trong chính ChiTietDon.cs đang có; dùng để hiển thị chi tiết và lấy lượng cần hoàn. Đặc tả UC-08.1 yêu cầu chi tiết bánh dù sequence 3.32 chỉ vẽ đơn và lịch sử.
- `TonBanh.HoanSoLuong(int)` bổ sung trong chính TonBanh.cs đang có.
- `LichSuDon` đặt tại Domain/KhachHang/UC08_TheoDoiVaHuyDon, giữ bảy thuộc tính và hai phương thức `LayTheoDon(int)`, `GhiChuyenTrangThai(int, string, string, int?, string)` cùng một file. Các UC sau tham chiếu lại lớp này.

Sequence 3.32: BLL → DonHang.TimTheoMaVaKhach → nếu đúng chủ mới LichSuDon.LayTheoDon. Danh sách trống được hiển thị bình thường theo đặc tả. Sequence 3.33: tìm đơn đúng chủ → ChiTietDon.LayTheoDon → nếu CHO_XAC_NHAN mới DonHang.HuyDon → TonBanh.HoanSoLuong → LichSuDon.GhiChuyenTrangThai. Hủy, hoàn lượng và lịch sử phải cùng giao dịch; lỗi bất kỳ bước nào hoàn tác toàn bộ.

Các tầng API, BLL, Contracts, Web và ApiClients của UC-08 đặt theo KhachHang/UC08_TheoDoiVaHuyDon; DAL tiếp tục dùng kho chung. Giữ nguyên schema 17 bảng/104 cột. Sau khi trình bày phần kỹ thuật cần bổ sung, người dùng yêu cầu tiếp tục làm UC-08; đã triển khai BLL/API/DAL và hàm khởi tạo nhận kho cho LichSuDon. Không tạo trước màn hình, endpoint hoặc phương thức rỗng cho UC-09/UC-13/UC-14.

### Tra file UC-08

| Thành phần | File/thư mục |
|---|---|
| Domain dùng chung | DonHang.cs, ChiTietDon.cs tại BackEnd/Domain/KhachHang/UC06_DatBanh; TonBanh.cs tại UC04_XemBanh |
| Domain lịch sử | BackEnd/Domain/KhachHang/UC08_TheoDoiVaHuyDon/LichSuDon.cs và IKhoLichSuDon.cs |
| BLL | BackEnd/BLL/KhachHang/UC08_TheoDoiVaHuyDon/DichVuTheoDoiVaHuyDon.cs |
| DAL | BackEnd/DAL/Repositories/KhoDonHang.cs, KhoChiTietDon.cs, KhoTonBanh.cs, KhoLichSuDon.cs |
| API | BackEnd/API/Controllers/KhachHang/UC08_TheoDoiVaHuyDon/DieuKhienTheoDoiVaHuyDon.cs |
| DTO | BackEnd/Contracts/Requests và Responses/KhachHang/UC08_TheoDoiVaHuyDon |
| Web/API client | FrontEnd/Web/KhachHang và ApiClients/KhachHang/UC08_TheoDoiVaHuyDon |
| Kiểm tra | BackEnd/KiemThu/UC08_TheoDoiVaHuyDon và FrontEnd/Web/KiemThu/UC08_TheoDoiVaHuyDon |

### API và cách dùng UC-08

- `GET /api/khach-hang/don-hang`: mã đơn, thời điểm tạo, tổng COD, trạng thái; trả `[]` khi chưa có đơn. Mới nhất trước.
- `GET /api/khach-hang/don-hang/{maDon}`: DTO gồm `donHang` (snapshot dùng lại DTO UC-06) và `lichSu`. Chỉ đúng chủ được đọc.
- `POST /api/khach-hang/don-hang/{maDon}/huy`: body `{ "lyDo": "Khách hàng hủy đơn khi chờ xác nhận." }`. Thành công 204; Web tải lại chi tiết từ API. Lý do mặc định có sẵn trong hộp xác nhận và được phép sửa, tối đa 255 ký tự. Không ghi đè ghi chú lúc đặt.
- Thiếu phiên 401, sai vai trò/hồ sơ bị khóa 403, sai chủ/không tồn tại 404, đầu vào sai 400, trạng thái không cho hủy hoặc lỗi hoàn tồn 409, lỗi SQL khác 503. Phản hồi controller không cache.

Đăng nhập khách → Đơn hàng của tôi (`#orders`) → Xem chi tiết (`#orders?maDon=...`). Có lọc trạng thái, tải/lỗi/trống/thử lại. Nút hủy chỉ hiện với CHO_XAC_NHAN; Quay lại không gửi yêu cầu. Đang gửi thì khóa nút; lỗi mạng hoặc 409 tải lại trạng thái để khách kiểm tra. Tải lại toàn bộ trình duyệt cần đăng nhập lại do phiên giữ trong bộ nhớ; sau đăng nhập trở lại mã đơn. Trang kết quả UC-06 có liên kết theo dõi đơn thật.

### Kiểm tra riêng UC-08

```powershell
dotnet build BackEnd/KiemThu/UC08_TheoDoiVaHuyDon/LoViSong.KiemThuTheoDoiDon.csproj --output BackEnd/KiemThu/UC08_TheoDoiVaHuyDon/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC08_TheoDoiVaHuyDon/obj/ChayKiemThu/LoViSong.KiemThuTheoDoiDon.dll
# Web cần Playwright/Edge như các UC trước:
dotnet BackEnd/KiemThu/UC08_TheoDoiVaHuyDon/obj/ChayKiemThu/LoViSong.KiemThuTheoDoiDon.dll --web
```

Đạt 38 yêu cầu HTTP (gồm chuẩn bị đơn qua UC-06/giỏ), kiểm tra sequence/rollback SQL thật và 11 trường hợp Web; build 0 lỗi/0 cảnh báo. Bao gồm: đúng chủ/vai trò, danh sách trống, snapshot khi sản phẩm đổi, hủy đồng thời chỉ một lần, các trạng thái không cho hủy, nhân viên xác nhận giữa bước đọc/ghi, lỗi hoàn mục thứ hai, lỗi sau ghi lịch sử rollback tất cả. Web kiểm tra xác nhận/quay lại, lỗi tải/thử lại, 409, chặn gửi lặp, danh sách sau hủy, sai chủ, đăng nhập sau reload, escape dữ liệu HTML và 375/768/1440 px. Bộ kiểm tra tự dọn dữ liệu tạm; không chạy lại toàn bộ dự án.

## UC-09 đã triển khai

Ngày 2026-11-30: UC-09.1 xem đơn được phân công, UC-09.2 giao thành công/thu COD, UC-09.3 báo giao thất bại đã nối Web–API–SQL Server. Đã đọc đặc tả, các lớp mục 4.3.8/4.3.12–4.3.16 và trực tiếp hình sequence 3.34–3.36. Người dùng đã đồng ý constructor nhận kho, interface/DAL, nhận biết giao dịch đang mở, BLL/API/DTO và Web bổ sung ngoài sơ đồ. Không thêm thuộc tính nghiệp vụ, bảng/cột hoặc phương thức Domain ngoài sơ đồ.

### UC liên quan và phần dùng chung

| UC | Điểm tích hợp |
|---|---|
| UC-01 | Dùng trang giao hàng và JWT chung; xác định mã NHAN_VIEN từ tài khoản, kiểm tra lại vai trò/loại/trạng thái tại database. |
| UC-06/06.1 | Dùng lại DonHang/ChiTietDon và lượng giữ; chỉ giao thành công mới giảm đồng thời hiện có/đang giữ. |
| UC-08 | Đọc được trạng thái và lịch sử thật sau cập nhật giao, không cần sao chép dữ liệu. |
| UC-13.4/13.5 | UC-09 nhận LAN_GIAO do UC-13 tạo; chỉ lần mới nhất đang giao mới được cập nhật. UC-13 khi triển khai phải khóa đơn trước lần giao, ghi phân công và đổi trạng thái cùng giao dịch; không giữ tồn lần hai. Giao thất bại vẫn giữ lượng để UC-13 quyết định giao lại/trả bánh. |
| UC-10/UC-12 | Dùng phiếu thu đã ghi; bàn giao/đối soát không tạo doanh thu mới. Chưa triển khai nghiệp vụ UC-10/UC-12 trong bước này. |

### File UC-09

| Tầng | Vị trí |
|---|---|
| Domain mới | BackEnd/Domain/NguoiGiaoHang/UC09_KetQuaGiaoHang: LanGiao.cs, PhieuThuCOD.cs, IKhoLanGiao.cs, IKhoPhieuThuCOD.cs |
| Domain dùng lại | DonHang.cs/ChiTietDon.cs tại KhachHang/UC06_DatBanh; TonBanh.cs tại UC04_XemBanh; LichSuDon.cs tại UC08_TheoDoiVaHuyDon |
| DAL | BackEnd/DAL/Repositories/KhoLanGiao.cs, KhoPhieuThuCOD.cs; bổ sung KhoDonHang/KhoTonBanh; GiaoDichDuLieu.DangThucHien là thuộc tính kỹ thuật giúp đọc cùng kết nối khi đang có khóa ghi |
| BLL | BackEnd/BLL/NguoiGiaoHang/UC09_KetQuaGiaoHang/DichVuKetQuaGiaoHang.cs |
| API/Contracts | BackEnd/API/Controllers/NguoiGiaoHang/UC09_KetQuaGiaoHang; BackEnd/Contracts/Requests và Responses/NguoiGiaoHang/UC09_KetQuaGiaoHang |
| Web/API client | FrontEnd/Web/NguoiGiaoHang/UC09_KetQuaGiaoHang và ApiClients/NguoiGiaoHang/UC09_KetQuaGiaoHang |
| Kiểm tra | BackEnd/KiemThu/UC09_KetQuaGiaoHang và FrontEnd/Web/KiemThu/UC09_KetQuaGiaoHang |

LanGiao có tám thuộc tính và bốn phương thức đang cần: LayTheoNguoiGiao(int), TimLanGiao(int), GhiNhanGiaoThanhCong(DateTime), GhiNhanGiaoThatBai(string, DateTime). PhieuThuCOD có năm thuộc tính, TimTheoLanGiao(int), TaoPhieuThu(int, decimal, int), KiemTraTienThu(decimal). Thuộc tính và phương thức ở cùng file lớp. DonHang bổ sung TimTheoMaId(int), HoanThanh(), GhiNhanGiaoThatBai(); TonBanh bổ sung ChotSoLuongBan(int). Các chữ ký này đều có trong sơ đồ lớp. Phương thức thuộc UC sau chưa tạo rỗng.

### Sequence và quy tắc lưu

1. UC-09.1: LanGiao.LayTheoNguoiGiao → DonHang.TimTheoMaId; đọc thêm ChiTietDon để hiển thị bánh, và phiếu thu nếu lần giao thành công. Chưa có phân công hiển thị trống theo đặc tả/quyết định đã chốt.
2. UC-09.2: TimLanGiao → TimTheoMaId → TimTheoLanGiao → kiểm tra quyền/trạng thái/tiền → GhiNhanGiaoThanhCong → TaoPhieuThu → HoanThanh → ChotSoLuongBan cho các bánh → GhiChuyenTrangThai.
3. UC-09.3: TimLanGiao → TimTheoMaId → kiểm tra quyền/trạng thái/lý do → LanGiao.GhiNhanGiaoThatBai → DonHang.GhiNhanGiaoThatBai → GhiChuyenTrangThai. Không tạo phiếu thu, không thay tồn.

Trước các lời gọi nghiệp vụ ghi, DAL khóa đơn rồi lần giao đúng người. Trong giao dịch, kho đọc đơn/lần giao/phiếu bằng chính kết nối đang giữ khóa. Chi tiết/tồn được đọc trước lượt ghi tồn; các bánh được chốt theo mã tăng dần. Các câu UPDATE/INSERT vẫn kiểm tra điều kiện tại lúc ghi. Gửi lặp trả 409, không chốt/thu thêm. Hai kết quả trái nhau đồng thời chỉ một bên được ghi. Không thu lần thứ hai trên một đơn dù chuyển sang lần giao khác. Lỗi bất kỳ bước nào rollback cả lần giao, phiếu thu, đơn, tồn và lịch sử. Lịch sử ghi mã tài khoản; phiếu thu ghi mã nhân viên giao hàng, không nhầm hai loại ID. Thời điểm được lưu UTC, thời điểm lần giao/phiếu trả có UTC để trình duyệt hiển thị đúng múi giờ.

### API và cách thử

Gốc `/api/nguoi-giao-hang/lan-giao`, yêu cầu vai trò GIAO_HANG:

- GET gốc: các lần giao thuộc chủ phiên; chưa được phân công trả `[]`.
- GET `/{maLanGiao}`: phân công, snapshot đơn/chi tiết, kết quả và số tiền đã thu thật.
- POST `/{maLanGiao}/thanh-cong`: `{ "soTienThu": 340000, "daGiaoVaThuTien": true }` (số tiền phải bằng tổng COD thực tế).
- POST `/{maLanGiao}/that-bai`: `{ "lyDo": "Không liên hệ được người nhận" }`.

POST thành công trả 204; 400 đầu vào/số tiền sai, 401 thiếu phiên, 403 sai vai trò/hồ sơ giao không hoạt động, 404 không tồn tại/sai phân công, 409 kết quả/trạng thái đã đổi hoặc lỗi nghiệp vụ tồn, 503 lỗi SQL khác. Web không nhận chủ đơn/người giao/tổng COD do người dùng tự gán.

Mở `FrontEnd/Web/NguoiGiaoHang/TrangGiaoHang.html`, đăng nhập người giao. Chọn Đang giao/Thành công/Thất bại/Tất cả; Xem chi tiết; chọn Đã giao & thu đủ COD hoặc Giao thất bại và xác nhận. Khi gửi khóa nút. Lỗi đầu vào giữ form; lỗi mạng hoặc xung đột tải lại kết quả, không tự gửi lại tiền. Dữ liệu thực tế được đọc từ API, không dùng driverId=1 hoặc đơn trong localStorage. Có thể thử tài khoản giaohang01 với phân công mẫu đã nhập, nhưng thao tác thành công sẽ sửa dữ liệu mẫu thật.

### Kiểm tra đúng phạm vi UC-09

```powershell
dotnet build BackEnd/KiemThu/UC09_KetQuaGiaoHang/LoViSong.KiemThuGiaoHang.csproj --output BackEnd/KiemThu/UC09_KetQuaGiaoHang/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC09_KetQuaGiaoHang/obj/ChayKiemThu/LoViSong.KiemThuGiaoHang.dll
# Web cần Playwright/Edge như các UC trước:
dotnet BackEnd/KiemThu/UC09_KetQuaGiaoHang/obj/ChayKiemThu/LoViSong.KiemThuGiaoHang.dll --web
```

Đạt **36 yêu cầu HTTP UC-09 và 13 trường hợp Web**, build 0 lỗi/0 cảnh báo. Có kiểm tra ba sequence bằng kho theo dõi trên SQL thật; rollback sau ghi lịch sử ở cả hai nhánh; lỗi chốt bánh thứ hai; phân công cũ; phiếu thu trên lần giao khác; hai yêu cầu thành công hoặc hai kết quả trái nhau đồng thời; số tiền/quyền/hồ sơ sai; nối trạng thái sang UC-08. Web kiểm tra trống/quyền, chi tiết/escape HTML, 375/768/1440px, tiền COD hiển thị đủ phần lẻ DECIMAL(14,2), xác nhận/quay lại, lỗi tải/thử lại, 400 giữ form, 409 tải lại, chặn gửi lặp, mất phản hồi sau commit, lý do thất bại, tải lại/đăng nhập lại và đổi người giao. Mọi dữ liệu thử có tiền tố riêng và được dọn theo FK; giữ nguyên tám đơn mẫu của người dùng. Chỉ biên dịch các kho giả lập UC trước bị ảnh hưởng bởi hợp đồng mới, không chạy lại toàn bộ bộ kiểm tra.

## UC-10 đã triển khai

Tra cứu/ghi nhận COD trên Web nhân viên, kiểm tra quản trị trên native Windows Forms. Xem [DoiSoatCOD.md](DoiSoatCOD.md) để tra lớp/phương thức, API, file từng tầng, ánh xạ sequence 3.37–3.39, quyền, giao dịch và kiểm tra.

Dùng chung `PhieuThuCOD` của UC-09, `DoiSoatCOD` ở Domain/DungChung/UC10_DoiSoatCOD và `NhatKyQuanTri` ở Domain/Admin/UC10_DoiSoatCOD. Không thêm bảng/cột. Điểm tích hợp UC-12 là phiếu thu thật; không cộng tiền bàn giao thành doanh thu. UC-13 không bị thay nghiệp vụ.

## UC-11 đã triển khai

Ngày 2026-11-30. Chỉ Admin dùng native Windows Forms → Quản lý nhân viên. Đã đọc đặc tả UC-11.1–11.3, lớp NhanVien/TaiKhoan/NhatKyQuanTri và trực tiếp ba hình sequence 3.40–3.42. Tạo nhân viên cửa hàng/người giao, tra cứu, sửa họ tên/điện thoại, đổi vai trò và khóa/mở. Không sửa tên đăng nhập hoặc đặt lại mật khẩu qua UC này.

### Lớp và file

| Phần | Vị trí / nội dung |
|---|---|
| Domain | `BackEnd/Domain/Admin/UC11_QuanLyNhanVien/NhanVien.cs`: sáu thuộc tính MaNhanVien, MaTaiKhoan, HoTen, LoaiNhanVien, SoDienThoai, TrangThai; các phương thức gốc LayDanhSach, TaoHoSo, TimTheoMa, CapNhatHoSo; helper private dùng chung kiểm tra đầu vào tạo/sửa |
| Tài khoản dùng lại | `BackEnd/Domain/DungChung/UC01_DangNhap/TaiKhoan.cs`: dùng lại KiemTraTrungTen/TaoTaiKhoan; thêm TimTheoMa/DoiTrangThai đúng sơ đồ và DoiVaiTro được người dùng cho phép |
| Nhật ký dùng lại | `BackEnd/Domain/Admin/UC10_DoiSoatCOD/NhatKyQuanTri.cs`: gọi GhiNhatKy, không sao chép lớp |
| DAL | `BackEnd/DAL/Repositories/KhoNhanVien.cs` và bổ sung đọc/sửa tài khoản trong `KhoTaiKhoan.cs`; interface IKhoNhanVien, IKhoTaiKhoan là phần kỹ thuật cần thiết |
| BLL | `BackEnd/BLL/Admin/UC11_QuanLyNhanVien/DichVuQuanLyNhanVien.cs` |
| API | `BackEnd/API/Controllers/Admin/UC11_QuanLyNhanVien/DieuKhienQuanLyNhanVien.cs` |
| DTO | `BackEnd/Contracts/Requests/Admin/UC11_QuanLyNhanVien/` và `Responses/Admin/UC11_QuanLyNhanVien/` |
| WinForms | `FrontEnd/Desktop/Admin/UC11_QuanLyNhanVien/UcNhanVien.cs`, `FrmNhanVien.cs`; phiên được truyền từ FrmQuanLy |
| Client | `FrontEnd/Desktop/ApiClients/Admin/UC11_QuanLyNhanVien/KhachQuanLyNhanVien.cs` |

Thuộc tính và phương thức mỗi lớp cùng file; Domain/DAL dùng chung. Chưa viết KiemTraDangHoatDong của NhanVien cho UC-13 chưa triển khai. Không thêm bảng/cột hoặc tài khoản mẫu. Phần kỹ thuật chỉ gồm các phụ thuộc cần cho UC này, dùng lại giao dịch/băm/nhật ký đã có, không thêm cơ chế phiên bản.

### Sequence và kiểm tra các nhánh

| Hình | Bên gọi BLL → Domain theo thứ tự | Điều kiện/kết quả đã đối chiếu |
|---|---|---|
| 3.40 / UC-11.1 | LayDanhSach → NhanVien.LayDanhSach → TaiKhoan.TimTheoMa từng hồ sơ | Kiểm tra Admin trước khi đọc; hiển thị hồ sơ/tài khoản, lọc tên/điện thoại/tài khoản. Trống là trạng thái bình thường theo quyết định đã chốt |
| 3.41 / UC-11.2 | TaoMoi → TaiKhoan.KiemTraTrungTen → TaoTaiKhoan → NhanVien.TaoHoSo → NhatKyQuanTri.GhiNhatKy | Sai dữ liệu/vai trò không tạo; trùng tên/điện thoại không để tài khoản thiếu hồ sơ; lỗi nhật ký rollback cả ba |
| 3.42 / UC-11.3 | CapNhat → NhanVien.TimTheoMa → TaiKhoan.TimTheoMa → NhanVien.CapNhatHoSo → [đổi vai trò] TaiKhoan.DoiVaiTro → [khóa/mở] TaiKhoan.DoiTrangThai → NhatKyQuanTri.GhiNhatKy | Không tồn tại trả 404; không được sửa Admin/khách. Còn LAN_GIAO DANG_GIAO thì chặn khóa/đổi vai trò, không xử lý phân công thay UC-13. Lỗi giữ dữ liệu cũ; nhật ký cùng transaction |

DoiVaiTro là phần bổ sung duy nhất về nghiệp vụ được người dùng đồng ý: CUA_HANG ↔ GIAO_HANG đồng bộ NHAN_VIEN.LoaiNhanVien và TAI_KHOAN.VaiTro. Sau đổi, đăng nhập lại nhận quyền mới; phiên cũ bị chặn ở nghiệp vụ yêu cầu vai trò/hồ sơ cũ. Khóa đặt tài khoản LOCKED và hồ sơ INACTIVE; mở đặt cả hai ACTIVE. Giữ nguyên ID, mật khẩu và liên kết đơn/lần giao/COD. Không cấp ADMIN qua UC-11.

### API và điểm tích hợp

- `GET /api/admin/nhan-vien?tuKhoa=...`, `GET /api/admin/nhan-vien/{maNhanVien}`.
- `POST /api/admin/nhan-vien`: HoTen, SoDienThoai, LoaiNhanVien, TenDangNhap, MatKhau. Mật khẩu tối thiểu 8 ký tự như quy tắc khởi tạo hiện có, chỉ lưu băm.
- `PUT /api/admin/nhan-vien/{maNhanVien}`: HoTen, SoDienThoai, LoaiNhanVien, TrangThaiTaiKhoan. Chỉ thay trạng thái sang ACTIVE hoặc LOCKED; INACTIVE cũ được giữ khi chỉ sửa hồ sơ.
- Mọi API chỉ ADMIN, đọc lại quyền/trạng thái tài khoản từ database; phản hồi và nhật ký không chứa mật khẩu/băm/token.
- UC-01 dùng chung tài khoản thật; UC-09/10 kiểm tra hồ sơ/quyền hiện tại; UC-13 sau này dùng lại NhanVien và cần kiểm tra trạng thái/vai trò trước khi phân công. Không viết trước nghiệp vụ UC-13.

### Kiểm tra đúng phạm vi UC-11

Đạt 39 yêu cầu HTTP: quyền, tạo hai loại nhân viên, dữ liệu sai, trùng tên/điện thoại, đồng bộ đổi vai trò/đăng nhập, khóa/mở, phân công đang giao và giữ lịch sử đơn/phiếu thu/tồn. Kiểm tra SQL thật chèn lỗi sau INSERT nhật ký xác nhận rollback cả tài khoản/hồ sơ khi tạo và cả hồ sơ/vai trò/trạng thái/nhật ký khi sửa. Đạt 8 trường hợp Windows Forms với API thật: bắt buộc/che mật khẩu, tạo và chống gửi lặp, bảng/tra cứu thật, tên đăng nhập chỉ đọc, sửa vai trò, trạng thái khóa/mở, trạng thái trống. Chỉ tạo/dọn dữ liệu thử; không chạy toàn bộ bộ kiểm tra các UC.

```powershell
dotnet build BackEnd/KiemThu/UC11_QuanLyNhanVien/LoViSong.KiemThuNhanVien.csproj --output BackEnd/KiemThu/UC11_QuanLyNhanVien/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC11_QuanLyNhanVien/obj/ChayKiemThu/LoViSong.KiemThuNhanVien.dll
dotnet build FrontEnd/Desktop/LoViSong.Desktop.csproj --output FrontEnd/Desktop/obj/KiemTraUC11
dotnet BackEnd/KiemThu/UC11_QuanLyNhanVien/obj/ChayKiemThu/LoViSong.KiemThuNhanVien.dll --desktop
```

Bộ kiểm tra mở API cổng riêng rồi tự đóng. Khi sử dụng bình thường, khởi động lại API và chạy Windows Forms → đăng nhập Admin → Quản lý nhân viên.

## UC-12 đã triển khai

Ngày 2026-11-30. Admin dùng Windows Forms → Báo cáo thống kê. Đã đối chiếu đặc tả UC-12.1–12.3, sơ đồ lớp và trực tiếp hình sequence 3.43–3.45. Người dùng chốt bánh bán chạy theo **ngày thu đủ COD**, cho phép phần kỹ thuật thật sự cần thiết.

### Lớp dùng chung và file

Không tạo bản sao Domain cho báo cáo. Thuộc tính/phương thức vẫn nằm cùng file lớp:

- `BackEnd/Domain/KhachHang/UC06_DatBanh/DonHang.cs`: thêm đúng phương thức gốc `LocTheoThoiGian(DateTime, DateTime, string)` và `DemTheoTrangThai(DateTime, DateTime)`.
- `BackEnd/Domain/KhachHang/UC06_DatBanh/ChiTietDon.cs`: thêm đúng `LayChiTietDaBan(DateTime, DateTime)` và `ThongKeBanChay(DateTime, DateTime, int)`.
- `BackEnd/Domain/NguoiGiaoHang/UC09_KetQuaGiaoHang/PhieuThuCOD.cs`: thêm đúng `TongDoanhThuThucThu(DateTime, DateTime)`, dùng lại `LayTheoKhoangNgay`.
- `Banh.TimTheoMa` dùng lại tại UC-04; vẫn tìm được bánh đã ngừng bán. Không sửa quyền xem bánh công khai của khách.
- DAL dùng các kho hiện có `KhoDonHang`, `KhoChiTietDon`, `KhoPhieuThuCOD`; chỉ bổ sung truy vấn đọc vào hai interface kho đơn/chi tiết. Điều kiện thu hợp lệ và chọn phiếu đầu tiên của mỗi đơn dùng chung qua hằng SQL trong KhoPhieuThuCOD, không tạo view hoặc bảng mới.
- BLL: `BackEnd/BLL/Admin/UC12_BaoCaoThongKe/DichVuBaoCao.cs`.
- API: `BackEnd/API/Controllers/Admin/UC12_BaoCaoThongKe/DieuKhienBaoCao.cs`; DTO trong `BackEnd/Contracts/Requests/Admin/UC12_BaoCaoThongKe/` và `Responses/Admin/UC12_BaoCaoThongKe/`.
- WinForms: `FrontEnd/Desktop/Admin/UC12_BaoCaoThongKe/UcBaoCao.cs`; client `FrontEnd/Desktop/ApiClients/Admin/UC12_BaoCaoThongKe/KhachBaoCao.cs`. Phiên Admin được truyền từ FrmQuanLy.

### Sequence → phương thức

| Hình | BLL gọi Domain theo thứ tự | Nhánh và cách tính |
|---|---|---|
| 3.43 / UC-12.1 | `DonHang.LocTheoThoiGian` → `DemTheoTrangThai` | Đơn lọc theo ngày tạo. Đủ tám trạng thái; không có đơn hiển thị 0; ngày sai trả 400 |
| 3.44 / UC-12.2 | `DonHang.LocTheoThoiGian` → `PhieuThuCOD.LayTheoKhoangNgay` → `TongDoanhThuThucThu` khi có dữ liệu | Bước lấy đơn hoàn thành không giới hạn ngày tạo để giữ đơn tạo trước kỳ. Kỳ doanh thu lọc bằng thời điểm thu đủ COD; không có phiếu hợp lệ trả 0 theo đặc tả |
| 3.45 / UC-12.3 | `ChiTietDon.LayChiTietDaBan` → `ThongKeBanChay` → `Banh.TimTheoMa` từng mã được xếp hạng | Ngày thu đủ COD như người dùng đã chốt. Nhóm lượng bán theo mã bánh, giảm dần; cùng lượng sắp theo mã. Bánh ngừng bán vẫn hiển thị; không có dữ liệu trả danh sách trống |

Phép đếm/xếp hạng nằm trong Domain, dùng lại truy vấn lọc hiện có trong cùng lớp. `DemTheoTrangThai` gọi lại phép lọc; `ThongKeBanChay` gọi lại phép đọc chi tiết; `TongDoanhThuThucThu` cộng danh sách phiếu hợp lệ. BLL giữ đúng đối tượng và thứ tự thông điệp, không đưa logic tổng hợp vào giao diện.

### Quy tắc dữ liệu và API

- Chỉ tính đơn HOAN_THANH, lần giao THANH_CONG, tiền thu bằng tổng COD và đúng người được phân công. Lọc theo phiếu hợp lệ đầu tiên của mỗi đơn trước khi lọc khoảng ngày, tránh cộng trùng cả trong kỳ và ở kỳ sau. Không đọc/cộng DOI_SOAT_COD.
- Doanh số bánh lấy `CHI_TIET_DON.thanh_tien` tại lúc đặt, không lấy giá bánh hiện tại và không gồm phí giao. Doanh thu COD gồm cả phí giao đã thu. Tổng lượng bánh gồm toàn bộ bánh, kể cả khi giới hạn bảng xếp hạng.
- `GET /api/admin/bao-cao?TuNgay=...&DenNgay=...&SoKetQua=10`. Hai thời điểm bắt buộc; số kết quả dương, mặc định 10. Chỉ ADMIN còn hoạt động được truy cập. Windows Forms gửi trọn ngày địa phương dưới dạng UTC, giữ đủ độ chính xác DATETIME2(7).
- Không ghi database, đổi schema, thêm dữ liệu mẫu, xuất báo cáo hoặc thay giao diện Tổng quan. Không triển khai trước UC-13/UC-15. UC-10 dùng lại truy vấn phiếu có loại trùng; các thao tác ghi UC-09/UC-10 không thay đổi.

### Kiểm tra đúng phạm vi

Đạt **16 yêu cầu HTTP UC-12**, gồm quyền, ngày sai/thiếu, số kết quả sai, đủ tám trạng thái, biên đầu/cuối ngày, ngày tạo khác ngày thu, đơn thiếu COD/đơn chưa hoàn thành bị loại, phiếu trùng ở kỳ sau, kỳ trống, bánh ngừng bán, giá snapshot và truy vấn COD dùng chung. So sánh dữ liệu SQL trước/sau xác nhận báo cáo chỉ đọc. Đạt **8 trường hợp Windows Forms**: tải thật, chiều cao nút/thông báo, bảng trạng thái, bảng bán chạy, chỉ đọc, ngày sai, kỳ trống/đổi kỳ và chưa đăng nhập. Đã xem ảnh bố cục màn hình. Chỉ biên dịch các kho kiểm tra UC-06/08/09 bị ảnh hưởng bởi interface; không chạy lại bộ kiểm tra các UC này.

```powershell
dotnet build BackEnd/KiemThu/UC12_BaoCaoThongKe/LoViSong.KiemThuBaoCao.csproj --output BackEnd/KiemThu/UC12_BaoCaoThongKe/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC12_BaoCaoThongKe/obj/ChayKiemThu/LoViSong.KiemThuBaoCao.dll
dotnet build FrontEnd/Desktop/LoViSong.Desktop.csproj --output FrontEnd/Desktop/obj/KiemTraUC12
dotnet BackEnd/KiemThu/UC12_BaoCaoThongKe/obj/ChayKiemThu/LoViSong.KiemThuBaoCao.dll --desktop
```

Fixture dùng dữ liệu tạm và tự dọn, API kiểm tra mở cổng riêng rồi tự đóng. Khởi động lại API khi sử dụng bản bình thường, mở Desktop → đăng nhập Admin → Báo cáo thống kê.

## UC-13 đã triển khai

Nhân viên cửa hàng dùng `FrontEnd/Web/NhanVien/TrangNhanVien.html#staff/orders`. Đã đọc đặc tả UC-13.1–13.5, sơ đồ lớp và trực tiếp năm hình sequence 3.46–3.50. Người dùng duyệt phần kỹ thuật tối thiểu, kiểm kê bánh trả về theo từng loại và phương thức ghi hướng xử lý khi chưa đổi trạng thái.

### File và lớp dùng chung

- BLL: `BackEnd/BLL/NhanVien/UC13_QuanLyDonHang/DichVuQuanLyDon.cs`.
- API: `BackEnd/API/Controllers/NhanVien/UC13_QuanLyDonHang/DieuKhienQuanLyDon.cs`. DTO trong Contracts/Requests và Responses/NhanVien/UC13_QuanLyDonHang.
- Web: `FrontEnd/Web/NhanVien/UC13_QuanLyDonHang/GiaoDienQuanLyDon.js`, `XuLyQuanLyDon.js`; client tại `FrontEnd/Web/ApiClients/NhanVien/UC13_QuanLyDonHang/KhachQuanLyDon.js`.
- `DonHang` ở Domain/KhachHang/UC06_DatBanh bổ sung đúng sơ đồ: LayTheoTrangThai, XacNhanHoacTuChoi, BatDauChuanBi, ChuyenDangGiao, XuLyGiaoThatBai. `ChiTietDon.LayTheoDon` dùng lại.
- `LanGiao` ở Domain/NguoiGiaoHang/UC09_KetQuaGiaoHang bổ sung đúng TaoLanGiao/LayTheoDon; không sao chép lớp hoặc sửa kết quả lần giao cũ.
- `NhanVien` ở Domain/Admin/UC11_QuanLyNhanVien bổ sung KiemTraDangHoatDong theo sơ đồ; dùng lại TimTheoMa/LayDanhSach và TaiKhoan để kiểm tra quyền thực tế của người giao.
- `TonBanh` tại UC-04 dùng lại HoanSoLuong và bổ sung DieuChinhTon theo sơ đồ để loại phần hư. `NhatKyTon` (7 thuộc tính, GhiBienDong theo lớp 4.3.9) ở Domain/DungChung/UC13_QuanLyDonHang; dùng chung cho UC-15 sau này.
- `LichSuDon` tại UC-08 giữ thuộc tính/phương thức cùng file, thêm GhiHuongXuLy đã được người dùng đồng ý. Trạng thái trước/sau đều GIAO_THAT_BAI khi chỉ ghi hướng xử lý.
- DAL dùng chung KhoDonHang, KhoLanGiao, KhoTonBanh, KhoNhanVien, KhoLichSuDon; thêm KhoNhatKyTon. Khóa đơn và ghi có điều kiện trong cùng giao dịch; không thêm bảng/cột hoặc cơ chế phiên bản mới.

### Sequence → lớp/phương thức

BLL kiểm tra danh tính nhân viên từ tài khoản thật. Helper XuLyTrongGiaoDich khóa đơn rồi đọc lại DonHang.TimTheoMaId cho mọi thao tác ghi. Các lời gọi nghiệp vụ tiếp theo:

| Hình / UC | Thứ tự trong BLL → Domain | Điều kiện/nhánh |
|---|---|---|
| 3.46 / 13.1 | DonHang.LayTheoTrangThai → ChiTietDon.LayTheoDon | Mặc định chờ xác nhận; tìm mã/tên người nhận/điện thoại, lọc trạng thái; trống là trạng thái bình thường theo quyết định đã chốt |
| 3.47 / 13.2 | DonHang.TimTheoMaId → ChiTietDon.LayTheoDon → DonHang.XacNhanHoacTuChoi → [từ chối] TonBanh.HoanSoLuong → LichSuDon.GhiChuyenTrangThai | Chỉ CHO_XAC_NHAN; từ chối cần lý do và chuyển TU_CHOI đã chốt. Xác nhận không giữ/trừ tồn thêm. Hoàn giữ/lịch sử lỗi rollback toàn bộ |
| 3.48 / 13.3 | DonHang.TimTheoMaId → BatDauChuanBi → LichSuDon.GhiChuyenTrangThai | Chỉ DA_XAC_NHAN → DANG_LAM; chuẩn bị bánh thành phẩm, không sản xuất |
| 3.49 / 13.4 | DonHang.TimTheoMaId → NhanVien.TimTheoMa → KiemTraDangHoatDong → LanGiao.TaoLanGiao → DonHang.ChuyenDangGiao → LichSuDon.GhiChuyenTrangThai | Chỉ DANG_LAM, đã đóng gói/bàn giao thực tế. Kiểm tra thêm tài khoản người giao ACTIVE, đúng vai trò; lần đầu là 1. Lỗi không để lại phân công hoặc trạng thái dở dang |
| 3.50 / 13.5 | DonHang.TimTheoMaId → LanGiao.LayTheoDon → DonHang.XuLyGiaoThatBai → [giao lại] LanGiao.TaoLanGiao → ChuyenDangGiao → LichSuDon.GhiChuyenTrangThai | Lần gần nhất thất bại, đơn GIAO_THAT_BAI, chưa có bất kỳ phiếu thu COD; giao lại dùng số lần tiếp theo và người giao hợp lệ |

Hai nhánh mở rộng đã duyệt cho UC-13.5:

- TRA_BANH: xác nhận đã nhận/kiểm tra đủ bánh; mỗi loại có một dòng kiểm kê, số hư từ 0 đến số đặt. DonHang.XuLyGiaoThatBai chuyển DA_HUY; sau đó hoàn lượng giữ, ghi HOAN_GIU, giảm hiện có phần hư qua DieuChinhTon và ghi DIEU_CHINH, cuối cùng ghi lịch sử. Tất cả cùng transaction. Bánh còn bán được chỉ giải phóng giữ, không cộng hiện có lần nữa. Ghi chú đầy đủ ở lịch sử đơn; nhật ký tồn kèm mã đơn/lý do theo giới hạn 255 ký tự.
- CHO_XU_LY: giữ GIAO_THAT_BAI, không đổi tồn/lần giao, gọi LichSuDon.GhiHuongXuLy để lưu ghi chú và tài khoản xử lý. Không ghi đè ghi chú khách hoặc snapshot đơn.

### API và giao diện

Chỉ NHAN_VIEN cửa hàng còn hoạt động được gọi `/api/nhan-vien/don-hang`:

- GET danh sách (`trangThai`, `tuKhoa`), GET `/{maDon}`, GET `/nguoi-giao`.
- POST `/{maDon}/quyet-dinh`: DongY, LyDo.
- POST `/{maDon}/chuan-bi`.
- POST `/{maDon}/ban-giao`: MaNguoiGiaoHang, DaBanGiaoThucTe.
- POST `/{maDon}/xu-ly-that-bai`: PhuongAn (GIAO_LAI/TRA_BANH/CHO_XU_LY), GhiChu và các xác nhận/kiểm kê tương ứng.

Web dùng phiên riêng của trang nhân viên, không dùng localStorage/DesignData cho nghiệp vụ đơn. Mở form đọc lại trạng thái; nếu đã đổi thì tải lại danh sách. Khi lưu BackEnd tiếp tục khóa/kiểm tra. Chặn gửi lặp; lỗi 400 giữ form, xung đột hoặc mất kết nối yêu cầu tải lại, không tự gửi lại thao tác tồn/phân công. Dữ liệu snapshot/lý do được escape trước khi hiển thị. Số đang giữ trong chi tiết được ghi rõ là tổng của hệ thống, không giả định có bảng phân bổ tồn riêng từng đơn.

### UC liên quan và kiểm tra

UC-06 giữ bánh một lần; UC-08 có thể hủy đồng thời với nhân viên xác nhận nhưng chỉ một bên thành công. UC-09 nhận phân công thật, giao lại không ghi đè lần cũ; giao thành công sau đó chốt bán/thu COD như đã có. UC-11 khóa/đổi vai trò được kiểm tra lại trước phân công. UC-12 tự đọc kết quả và phiếu thu thật; trả bánh/từ chối không phát sinh doanh thu. UC-15 sau này dùng lại TonBanh/NhatKyTon, chưa triển khai trước giao diện/nghiệp vụ UC-15.

Đạt **56 yêu cầu HTTP UC-13**, gồm quyền/đầu vào, xác nhận/chuẩn bị, người giao sai/ngừng hoạt động, bàn giao và giao lại, kết quả UC-09, ghi hướng xử lý, kiểm kê trả bánh, từ chối đồng thời, nhân viên xác nhận tranh chấp với khách hủy, giữ snapshot/lịch sử/tồn. Chèn lỗi sau INSERT lịch sử và sau nhật ký tồn thứ hai trên SQL thật để chứng minh rollback từ chối, phân công và trả bánh. Đạt **10 trường hợp Web**: tải/lọc, 375/768/1440px, snapshot an toàn, xác nhận/chống gửi lặp/chuẩn bị, xác nhận bàn giao, hướng xử lý, trả bánh từng loại, 400 giữ form/409 tải lại, trống/lỗi kết nối/thử lại và đăng xuất. Đã xem ảnh bố cục. Chỉ biên dịch kho kiểm tra UC-06/07/08/09 bị ảnh hưởng bởi interface; không chạy lại toàn bộ các UC cũ.

```powershell
dotnet build BackEnd/KiemThu/UC13_QuanLyDonHang/LoViSong.KiemThuQuanLyDon.csproj --output BackEnd/KiemThu/UC13_QuanLyDonHang/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC13_QuanLyDonHang/obj/ChayKiemThu/LoViSong.KiemThuQuanLyDon.dll
# Web cần Playwright/Edge; có thể cấu hình LOVISONG_PLAYWRIGHT/LOVISONG_BROWSER.
dotnet BackEnd/KiemThu/UC13_QuanLyDonHang/obj/ChayKiemThu/LoViSong.KiemThuQuanLyDon.dll --web
```

Fixture tạm được tự dọn theo FK, không sửa dữ liệu/tài khoản mẫu. API kiểm tra chạy cổng riêng và tự đóng. Khi sử dụng bình thường, khởi động lại API rồi vào Web nhân viên → Xử lý đơn hàng.

## UC-14 đã triển khai

Đã đối chiếu đặc tả UC-14.1/14.2, lớp KhachHang/TaiKhoan/DonHang/NhatKyQuanTri và trực tiếp hình sequence 3.51/3.52. Phần kỹ thuật tối thiểu được người dùng duyệt: kho tìm kiếm, BLL/API/DTO, hai giao diện, kiểm tra trạng thái đã đọc, đồng bộ hồ sơ/tài khoản và nhật ký trong cùng giao dịch. Không thay schema 17 bảng/104 cột.

### File và lớp dùng chung

- Domain: `KhachHang.TimKiem(string)` đúng sơ đồ, nằm cùng thuộc tính/phương thức ở `BackEnd/Domain/KhachHang/UC02_DangKy/KhachHang.cs`. Dùng lại `DonHang.LayTheoKhach`, `TaiKhoan.TimTheoMa/DoiTrangThai`, `NhatKyQuanTri.GhiNhatKy`; không sao chép lớp theo UC.
- DAL: `KhoKhachHang.TimKiem` tìm tên/điện thoại/mã, kể cả khách đang khóa; dùng kết nối và khóa giao dịch khi Admin cập nhật. `KhoTaiKhoan.DoiTrangThai` đồng bộ ACTIVE↔NORMAL, LOCKED↔BLOCKED cho khách; giữ đồng bộ nhân viên của UC-11.
- BLL dùng chung: `BackEnd/BLL/DungChung/UC14_QuanLyKhachHang/DichVuTraCuuKhachHang.cs`. BLL Admin: `BackEnd/BLL/Admin/UC14_QuanLyKhachHang/DichVuKhoaMoKhachHang.cs`.
- API: `BackEnd/API/Controllers/DungChung/UC14_QuanLyKhachHang/DieuKhienQuanLyKhachHang.cs`; GET `/api/quan-ly-khach-hang?tuKhoa=...`, GET `/{maKhachHang}`, PUT `/{maKhachHang}/trang-thai`. DTO phản hồi ở Contracts/Responses/DungChung/UC14_QuanLyKhachHang; yêu cầu ghi ở Contracts/Requests/Admin/UC14_QuanLyKhachHang.
- Web: `FrontEnd/Web/NhanVien/UC14_QuanLyKhachHang` và ApiClients/NhanVien tương ứng. Nhân viên vào `TrangNhanVien.html#staff/customers`, chỉ tìm/xem hồ sơ và lịch sử đơn; không có khóa/mở hoặc sửa liên hệ.
- Windows Forms: `FrontEnd/Desktop/Admin/UC14_QuanLyKhachHang/UcKhachHang.cs`, `FrmHoSoKhachHang.cs`, `FrmKhoaMoKhachHang.cs`; client ở ApiClients/Admin/UC14_QuanLyKhachHang. Admin vào Quản lý khách hàng → Xem hồ sơ hoặc Khóa/Mở. Lý do khóa bắt buộc; nút Xác nhận thực hiện thao tác, Hủy không ghi dữ liệu.

### Sequence → lớp/phương thức

| Hình / UC | Bên gọi và thứ tự nghiệp vụ | Điều kiện/kết quả |
|---|---|---|
| 3.51 / 14.1 | Giao diện → API → DichVuTraCuuKhachHang → KhachHang.TimKiem → DonHang.LayTheoKhach | Kiểm tra quyền thực tế của nhân viên/Admin trước đọc dữ liệu; từ khóa được trim. Mở hồ sơ chọn đúng mã khách. Không tìm thấy trả bảng trống theo đặc tả và quyết định đã chốt, không coi là lỗi. |
| 3.52 / 14.2 | Windows Forms xác nhận → API → DichVuKhoaMoKhachHang → KhachHang.TimKiem → TaiKhoan.TimTheoMa → TaiKhoan.DoiTrangThai → NhatKyQuanTri.GhiNhatKy | Chỉ Admin đang hoạt động, khách/tài khoản đúng vai trò; khóa cần lý do. Khóa đọc trong transaction và so cả hai trạng thái đã hiển thị; sai hoặc đã có trạng thái đích trả 409, không ghi đè. Ghi trạng thái/nhật ký cùng transaction; bất kỳ lỗi lưu nào rollback. |

Tra cứu đọc thêm `TaiKhoan.TimTheoMa` để hiển thị trạng thái truy cập thật và kiểm tra vai trò khách. Đây là phần kỹ thuật đã duyệt, không thêm phương thức Domain. Quyền lấy từ token và database; không nhận danh tính người thao tác từ form. Nhật ký lưu trạng thái trước/sau và lý do, không chứa mật khẩu. Khóa không sửa liên hệ, đơn, lịch sử, giỏ hoặc tồn; khách bị khóa không đăng nhập được và token cũ không đọc được giỏ theo cơ chế kiểm tra tài khoản hiện có.

### UC liên quan và kiểm tra

UC-01 dùng trạng thái tài khoản để từ chối đăng nhập. UC-03 và UC-06/07 tiếp tục kiểm tra tài khoản thực tế; UC-08 dùng chung lịch sử đơn theo mã khách. UC-11 dùng chung TaiKhoan.DoiTrangThai; UC-13 có cùng quyền nhân viên cửa hàng. Không triển khai trước nghiệp vụ UC-15.

Đạt **25 yêu cầu HTTP** UC-14: quyền theo tác nhân, từ khóa/mã/điện thoại, hồ sơ và số đơn thật, email trống, lỗi đầu vào/không tìm thấy, lý do bắt buộc, đồng bộ khóa/mở, đăng nhập/token cũ, trạng thái đã đổi và bảo toàn đơn/liên hệ. Gây lỗi sau INSERT nhật ký trên SQL thật chứng minh rollback cả tài khoản/hồ sơ/nhật ký. Kiểm tra riêng phương thức DoiTrangThai vẫn đồng bộ nhân viên UC-11. Chỉ biên dịch kho kiểm tra UC-03 bị ảnh hưởng bởi interface, không chạy lại toàn bộ UC cũ.

Web đạt tra cứu, hồ sơ chỉ đọc, escape HTML, 375/768/1440px, trạng thái trống, lỗi mạng/thử lại và đăng xuất. WinForms đạt tìm/hồ sơ, kiểm tra lý do, khóa/mở thật, trạng thái cũ 409, tải lại bảng, trống và thiếu phiên. Đã xem ảnh hai giao diện. Bộ kiểm tra dùng dữ liệu tạm, API cổng riêng và tự dọn dữ liệu/tiến trình; không thay tài khoản mẫu.

```powershell
dotnet build BackEnd/KiemThu/UC14_QuanLyKhachHang/LoViSong.KiemThuQuanLyKhachHang.csproj --output BackEnd/KiemThu/UC14_QuanLyKhachHang/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC14_QuanLyKhachHang/obj/ChayKiemThu/LoViSong.KiemThuQuanLyKhachHang.dll
# Web cần Playwright/Edge, cấu hình LOVISONG_PLAYWRIGHT/LOVISONG_BROWSER nếu cần.
dotnet BackEnd/KiemThu/UC14_QuanLyKhachHang/obj/ChayKiemThu/LoViSong.KiemThuQuanLyKhachHang.dll --web
dotnet build FrontEnd/Desktop/LoViSong.Desktop.csproj --output FrontEnd/Desktop/obj/KiemThuUC14
dotnet BackEnd/KiemThu/UC14_QuanLyKhachHang/obj/ChayKiemThu/LoViSong.KiemThuQuanLyKhachHang.dll --desktop
```

## UC-15 đã triển khai

Đã đọc đặc tả UC-15.1–15.4, các lớp 4.3.6–4.3.9/NhatKyQuanTri và trực tiếp bốn hình sequence 3.53–3.56. Người dùng duyệt ba ý, giới hạn đúng UC-15: kỹ thuật tối thiểu cho kho/giao dịch/BLL/API/DTO/hai giao diện; thêm `Banh.DoiTrangThaiBan(string)` để mở lại/đổi trạng thái; cho nhật ký NHAP_THEM bằng 0 riêng khi lý do là “Khởi tạo tồn ban đầu”. Điều chỉnh thông thường vẫn khác 0. Không thay schema 17 bảng/104 cột, không thêm quản lý danh mục hoặc upload tệp ảnh.

### Vị trí mã nguồn và dùng chung

- Domain: `BackEnd/Domain/KhachHang/UC04_XemBanh/Banh.cs` bổ sung đúng KiemTraTrungTen/TaoBanh/CapNhatThongTin/NgungBan và DoiTrangThaiBan đã duyệt. `TonBanh.cs` cùng thư mục bổ sung KhoiTaoTon; dùng lại TinhSoKhaDung/DieuChinhTon. Thuộc tính và phương thức vẫn cùng file, không sao chép lớp sang UC-15.
- Dùng lại `DanhMucBanh.TimTheoMa`, `NhatKyTon.GhiBienDong` ở Domain/DungChung/UC13_QuanLyDonHang và `NhatKyQuanTri.GhiNhatKy`. Quyền thực tế/mã nhân viên Admin lấy bằng `IKhoDoiSoatCOD.TimNhanVienTheoTaiKhoan`, không nhận ID người thao tác từ form.
- DAL dùng chung: KhoBanh thêm đọc quản lý/tạo/sửa/trạng thái; KhoTonBanh thêm khởi tạo. TimTheoMa và đọc tồn dùng cùng kết nối/khóa khi có giao dịch. Unique tên, phép ghi tồn có điều kiện và transaction bảo đảm không trùng tên, thiếu lượng giữ hoặc tạo bánh dở dang.
- BLL: `BackEnd/BLL/Admin/UC15_QuanLyBanh/DichVuQuanLyBanh.cs`; đọc dùng chung ở `BackEnd/BLL/DungChung/UC15_QuanLyBanh/DichVuTraCuuTon.cs`. Contracts/Requests/Admin và Responses/DungChung có thư mục UC15_QuanLyBanh tương ứng.
- API: `BackEnd/API/Controllers/DungChung/UC15_QuanLyBanh/DieuKhienQuanLyBanh.cs`. GET `/api/quan-ly-banh` có tuKhoa/maBanh/maDanhMuc cho nhân viên/Admin; POST tạo, PUT `/{maBanh}` sửa/trạng thái và POST `/{maBanh}/dieu-chinh-ton` chỉ Admin.
- WinForms: `FrontEnd/Desktop/Admin/UC15_QuanLyBanh/UcQuanLyBanh.cs`, `UcTonBanh.cs`, `FrmBanh.cs`; client tại ApiClients/Admin/UC15_QuanLyBanh. Trang tồn kế thừa phần tải/lỗi/API của trang bánh, không lặp các hàm. Mở Quản lý bánh → Thêm/Cập nhật; trạng thái trong form có Đang bán/Tạm ngừng/Hết hàng. Mở Tồn bánh → Điều chỉnh, nhập lượng tăng/giảm và lý do.
- Web nhân viên: `FrontEnd/Web/NhanVien/UC15_QuanLyBanh/GiaoDienTraCuuTon.js`, `XuLyTraCuuTon.js`; client tại ApiClients/NhanVien/UC15_QuanLyBanh. Vào `TrangNhanVien.html#staff/stock`. Chỉ tra cứu, không có thao tác sửa tồn.

### Sequence → lớp/phương thức

| Hình / UC | Thứ tự BLL → Domain | Nhánh/điều kiện |
|---|---|---|
| 3.53 / 15.1 | DanhMucBanh.TimTheoMa → Banh.KiemTraTrungTen → Banh.TaoBanh → TonBanh.KhoiTaoTon → NhatKyTon.GhiBienDong | Danh mục hoạt động, tên không trùng, giá dương tối đa hai số lẻ, tồn nguyên không âm. Trạng thái tạo mặc định DANG_BAN; áp dụng trạng thái form qua phương thức đã duyệt trong cùng transaction. Tồn bằng 0 vẫn ghi nhật ký khởi tạo. |
| 3.54 / 15.2 | Banh.TimTheoMa → DanhMucBanh.TimTheoMa → Banh.CapNhatThongTin → [TAM_NGUNG] NgungBan / [trạng thái khác] DoiTrangThaiBan | Kiểm tra dữ liệu trước lưu; UNIQUE chặn trùng tên. Không thay chi tiết đơn cũ hoặc tồn. Mở lại chỉ đổi trạng thái, không tự tăng tồn. |
| 3.55 / 15.3 | Banh.TimTheoMa → TonBanh.TinhSoKhaDung → TonBanh.DieuChinhTon → NhatKyTon.GhiBienDong → NhatKyQuanTri.GhiNhatKy | Tồn hiện tại được đọc/khóa trong transaction; lượng khác 0, lý do bắt buộc, hiện có mới không nhỏ hơn đang giữ và không vượt INT. Lưu trước/sau và Admin. Bất kỳ lỗi ghi nào rollback tồn và nhật ký. |
| 3.56 / 15.4 | [chọn mã] Banh.TimTheoMa → [chọn danh mục] Banh.LocTheoDanhMuc → TonBanh.TinhSoKhaDung | Mặc định danh sách nội bộ do kho đọc; không thay hành vi danh sách công khai UC-04/05. Lọc vẫn giữ bánh tạm ngừng để cảnh báo. Không có bánh trả trống theo quyết định đã chốt; mã không tồn tại trả 404. Thiếu tồn trả số null/cảnh báo, không tự gán 0; lỗi API bỏ số liệu cũ. |

Ảnh nhận đường dẫn `/Web/Assets/images/...` hoặc URL HTTP(S), lưu đúng hinh_anh_url hiện có. Form giữ thông tin khi lỗi nhập/lưu; chặn gửi lặp. Mất kết nối hoặc quá hạn lúc ghi yêu cầu đóng form/tải lại để kiểm tra kết quả, không tự gửi lại điều chỉnh tồn. Không sửa dữ liệu mẫu hay thông tin đơn hàng.

### UC liên quan và kiểm tra

UC-04/05 đọc tên, giá và trạng thái hiện hành. UC-06/07 tiếp tục kiểm tra giá, trạng thái và khả dụng trước giỏ/đặt bánh. UC-08/09/13 dùng chung hoàn giữ/chốt bán/điều chỉnh tồn; UC-15 không thay nghiệp vụ các UC này. UC-12 giữ doanh số theo giá snapshot. UC-15.3 không tự hủy đơn để giảm tồn; nếu lượng mới thiếu phần đang giữ thì từ chối.

Đạt **29 yêu cầu HTTP**: quyền, thêm/khởi tạo 0/nhật ký, trùng tên, giá sai/số lẻ, danh mục sai, tồn âm, lý do, tăng/giảm/vượt INT/thiếu lượng giữ, sửa/ngừng/mở, giá công khai mới và bảo toàn snapshot/tồn đơn cũ, lọc/trống/thiếu dữ liệu tồn. Gây lỗi sau INSERT nhật ký tồn khi tạo và sau nhật ký quản trị khi điều chỉnh để chứng minh rollback SQL thật. Kiểm tra riêng thêm nhánh bánh ngừng bán khi lọc danh mục và cảnh báo danh mục ngừng sử dụng.

Web đạt tên/mã/danh mục, phép tính khả dụng thật, chỉ đọc, cảnh báo, escape HTML, 375/768/1440px, trống/lỗi/thử lại/đăng xuất. WinForms đạt hai trang, thêm/sửa/ngừng qua form, lý do, từ chối giảm âm, điều chỉnh đúng và bảng trống. Đã xem ảnh bảng/biểu mẫu. Các kho kiểm tra UC-05/06/07/08/09 bị ảnh hưởng interface chỉ được biên dịch, không chạy lại toàn bộ các UC cũ. Dữ liệu thử và API cổng riêng tự dọn sau chạy.

```powershell
dotnet build BackEnd/KiemThu/UC15_QuanLyBanh/LoViSong.KiemThuQuanLyBanh.csproj --output BackEnd/KiemThu/UC15_QuanLyBanh/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC15_QuanLyBanh/obj/ChayKiemThu/LoViSong.KiemThuQuanLyBanh.dll
# Kiểm tra riêng cảnh báo/lọc, không chạy lại các luồng ghi:
dotnet BackEnd/KiemThu/UC15_QuanLyBanh/obj/ChayKiemThu/LoViSong.KiemThuQuanLyBanh.dll --tra-cuu
# Web cần Playwright/Edge; có thể cấu hình LOVISONG_PLAYWRIGHT/LOVISONG_BROWSER.
dotnet BackEnd/KiemThu/UC15_QuanLyBanh/obj/ChayKiemThu/LoViSong.KiemThuQuanLyBanh.dll --web
dotnet build FrontEnd/Desktop/LoViSong.Desktop.csproj --output FrontEnd/Desktop/obj/KiemThuUC15
dotnet BackEnd/KiemThu/UC15_QuanLyBanh/obj/ChayKiemThu/LoViSong.KiemThuQuanLyBanh.dll --desktop
```

## Đồng bộ Tổng quan và Báo cáo ngày 2026-12-03

- `FrontEnd/Desktop/Admin/UcTongQuan.cs` nhận phiên Admin từ FrmQuanLy và dùng lại `KhachBaoCao.XemAsync`. Mặc định từ hôm nay trừ 6 ngày đến hết hôm nay, giống khoảng mặc định của Báo cáo. Không còn DesignData hoặc số ghi cố định trên Tổng quan.
- Bốn thẻ dùng chung `UcBaoCao.TaoTongHop`: doanh thu thực thu, đơn tạo trong kỳ, đơn đã thu COD và bánh đã bán. So sánh hai trang khi cùng khoảng ngày và dữ liệu chưa thay đổi giữa hai lần tải. Báo cáo vẫn cho chọn kỳ khác.
- Biểu đồ `Admin/BieuDoDoanhThu.cs` đọc thêm bảy báo cáo ngày qua cùng API hiện có. Giá trị/thang vẽ và mô tả truy cập lấy từ phản hồi thật. Bánh bán chạy và trạng thái đơn lấy từ báo cáo cả kỳ; bảng đơn mẫu đã được bỏ. Không thêm endpoint, nghiệp vụ Domain, truy vấn DAL hoặc schema.
- Có Cập nhật, tải/rỗng/lỗi/thử lại và hủy khi rời trang. Khi lỗi không giữ số liệu cũ hoặc điền dữ liệu mẫu.
- Font Desktop thống nhất Segoe UI Regular/Bold, label dùng GDI như bảng; biểu đồ dùng TextRenderer. Chỉ số tự co cỡ chữ theo thẻ, cột giữ độ rộng đủ tiêu đề và dấu tiếng Việt.
- Kiểm tra riêng `--kiem-tra-tong-quan`: HTTP cục bộ có phản hồi kiểm soát để đối chiếu hai trang cùng kỳ/cùng chỉ số, bảy ngày doanh thu, rỗng/lỗi/thử lại/thiếu phiên, font và ảnh ở chiều rộng trang tương ứng cửa sổ 1120/1360px. Không thay database. API thật chưa chạy tại thời điểm kiểm tra này nên chưa đối chiếu lại với database đang vận hành.

## Thao tác nhanh UC-13 ngày 2026-12-03

Chỉ chỉnh Web nhân viên UC-13, dùng lại API và nghiệp vụ hiện có. UC-09 nhận đơn sau bước bàn giao chuyển DANG_GIAO; xác nhận đơn chưa phải phân công giao hàng. Không đổi Domain, DAL hoặc schema.

| Sequence | Thao tác giao diện → API hiện có | Thứ tự nghiệp vụ được giữ |
|---|---|---|
| Hình 3.47 | Nút Xác nhận đơn → POST quyet-dinh | Đọc đơn/chi tiết → xác nhận → ghi lịch sử; không giữ tồn lần hai. Từ chối có lý do vẫn ở chi tiết. |
| Hình 3.48 | Nút Bắt đầu chuẩn bị → POST chuan-bi | Đọc đơn → BatDauChuanBi → ghi lịch sử. |
| Hình 3.49 | Nút Phân công & bàn giao → chọn người giao/xác nhận thực tế → POST ban-giao | Đọc đơn → kiểm tra người giao → tạo lần giao → DANG_GIAO → ghi lịch sử. |

`GiaoDienQuanLyDon.js` dùng chung gợi ý bước tiếp theo cho dòng và chi tiết. `XuLyQuanLyDon.js` đọc lại đơn trước thao tác, dùng payload cũ rồi đọc lại kết quả và cập nhật dòng. Nhóm mặc định Đơn đang xử lý gồm CHO_XAC_NHAN, DA_XAC_NHAN, DANG_LAM, DANG_GIAO; gọi GET danh sách với `trangThai=` rồi lọc nhóm tại Web. Khi chọn một trạng thái cụ thể, đơn rời trạng thái đó được bỏ khỏi kết quả. Giữ từ khóa và bộ lọc; chặn thao tác lặp lúc đang đọc/ghi. Khi trạng thái đã đổi thì tải lại, không ghi theo nút cũ; không tự gửi lại POST sau lỗi.

Kiểm tra riêng bằng `node FrontEnd/Web/KiemThu/UC13_QuanLyDonHang/KiemTraThaoTacNhanh.cjs`: Edge chạy Web thật với API giả lập, đạt luồng ba bước, bắt buộc người giao/xác nhận thực tế, giữ dòng/bộ lọc, chỉ thay dòng bị ảnh hưởng, bấm lặp, trạng thái cũ, lỗi 400/409, phản hồi bị ngắt sau header, lọc riêng và đăng xuất. Đã xem ảnh 375/1440px; bảng cuộn ngang bên trong trên màn hình hẹp. Không ghi database thật hoặc chạy lại toàn bộ kiểm tra UC.
