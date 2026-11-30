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
| UC-13 | Xử lý đơn hàng | Web/NhanVien/UC13_XuLyDonHang |
| UC-14.1 | Tra cứu khách hàng | Web/NoiBoDungChung/UC14_1_TraCuuKhachHang; Desktop/Admin/UC14_QuanLyKhachHang |
| UC-14.2 | Khóa hoặc mở tài khoản khách | Desktop/Admin/UC14_QuanLyKhachHang |
| UC-15.1–15.3 | Thêm, sửa bánh và điều chỉnh tồn | Desktop/Admin/UC15_QuanLyBanh |
| UC-15.4 | Tra cứu tồn | Web/NhanVien/UC15_4_TraCuuTon |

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
