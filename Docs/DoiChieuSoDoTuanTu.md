# Đối chiếu sơ đồ tuần tự (Sequence Diagram) với mã nguồn

Cập nhật 2026-11-30 sau yêu cầu sửa đúng sequence. Nguồn: `C:/Users/gauba/Downloads/C6_Nhom07_Da_chinh_sua.docx`, các hình 3.18–3.39. Đã đọc trực tiếp hình sequence trong tài liệu, không suy ra chỉ từ đặc tả văn bản hoặc sơ đồ lớp.

## Quyết định người dùng đã chốt

- Bám đối tượng tham gia, bên gọi, thứ tự thông điệp và nhánh của sequence cùng sơ đồ lớp. Thuộc tính/phương thức của một lớp giữ chung file; lớp dùng chung chỉ có một bản.
- Khi sequence gọi danh sách/giỏ trống hoặc từ khóa rỗng là “lỗi” nhưng đặc tả cho phép trạng thái trống/danh sách mặc định, **giữ hành vi theo đặc tả**. Người dùng đã chọn rõ ngày 2026-11-30; không đổi các trường hợp này thành lỗi HTTP hoặc thông báo lỗi gây hiểu nhầm.
- UC-03 đã được phép thêm `DiaChiGiao.TaoDiaChi` cho khách chưa có địa chỉ. Luồng thêm mới vẫn giữ; không gọi cập nhật một địa chỉ chưa tồn tại.
- API, DAL, JWT, băm mật khẩu, transaction, khóa khi ghi và đọc lại sau commit là các chi tiết triển khai bổ sung. Chúng không thay thế hoặc bỏ qua các lời gọi nghiệp vụ trong sequence.

## Bảng ánh xạ

| Hình / UC | Lời gọi nghiệp vụ trong sequence | Vị trí triển khai và kết quả đối chiếu |
|---|---|---|
| 3.18 / UC-01 | Control → TaiKhoan: `TimTheoTen`, `KiemTraMatKhau`, `KiemTraHoatDong`, thành công mới `LayVaiTro` | [DichVuDangNhap.cs](../BackEnd/BLL/DungChung/UC01_DangNhap/DichVuDangNhap.cs), sau xác thực [BoTaoPhienDangNhap.cs](../BackEnd/API/Authorization/BoTaoPhienDangNhap.cs) gọi lấy vai trò để phát hành JWT. Giữ luồng đã khớp. |
| 3.19 / UC-02 | Kiểm tra trùng tên → trùng liên hệ → tạo tài khoản → tạo hồ sơ | [DichVuDangKy.cs](../BackEnd/BLL/KhachHang/UC02_DangKy/DichVuDangKy.cs). Hai lệnh tạo cùng transaction; lỗi đầu vào/trùng dừng trước tạo. Giữ luồng đã khớp. |
| 3.20 / UC-03.1 | `KhachHang.TimTheoTaiKhoan` → xác nhận hồ sơ → `DiaChiGiao.LayTheoKhach` | [DichVuThongTinCaNhan.XemThongTin](../BackEnd/BLL/KhachHang/UC03_ThongTinCaNhan/DichVuThongTinCaNhan.cs). Giữ luồng đã khớp; quyền lấy từ JWT. |
| 3.21 / UC-03.2 | Tìm hồ sơ → lấy địa chỉ → xác nhận hợp lệ/chủ sở hữu → `CapNhatLienHe` → `CapNhatDiaChi` | `DichVuThongTinCaNhan.CapNhatHoSo` lưu hai bước trong một transaction. Web chọn địa chỉ trong form hồ sơ, gửi một PUT chứa cả liên hệ và địa chỉ. Lỗi bước địa chỉ rollback liên hệ. |
| 3.22 / UC-04.1 | `Banh.LayDangBan` → `TonBanh.TinhSoKhaDung` → hiển thị | [DichVuXemBanh.XemDanhSach](../BackEnd/BLL/KhachHang/UC04_XemBanh/DichVuXemBanh.cs). Giữ luồng chính; đọc thêm danh mục để hiển thị. Danh sách trống theo quyết định ở trên. |
| 3.23 / UC-04.2 | `Banh.TimTheoMa` → xác nhận bánh → `TonBanh.TinhSoKhaDung` | `DichVuXemBanh.XemChiTiet`. Kiểm tra thêm danh mục hoạt động; bánh không khả dụng trả 404, không sửa dữ liệu. Giữ luồng đã khớp. |
| 3.24 / UC-05.1 | BLL → `Banh.TimTheoTen` → `DanhMucBanh.TimTheoMa` → hiển thị | [DichVuTimKiemBanh.TimKiem](../BackEnd/BLL/KhachHang/UC05_TimKiemBanh/DichVuTimKiemBanh.cs), nhánh không chọn danh mục. Tra mỗi mã danh mục xuất hiện trong kết quả một lần rồi dùng dữ liệu đã xác nhận để ghép phản hồi. |
| 3.25 / UC-05.2 | BLL → `DanhMucBanh.TimTheoMa` → nếu hoạt động mới `Banh.LocTheoDanhMuc` | Cùng dịch vụ UC-05, nhánh có mã danh mục. Danh mục thiếu/ngừng trả danh sách trống và không tiếp tục lọc bánh. Khi kết hợp từ khóa, gọi thêm `TimTheoTen` và lấy giao hai tập kết quả. |
| 3.26 / UC-06 | Control → `GioHang.TimTheoKhach` → `MucGioHang.LayTheoGio` → `DonHang.KiemTraThongTinGiao` → giữ bánh → `DonHang.TaoDon` → `ChiTietDon.TaoChiTiet` → `DonHang.TinhTongCOD` | [DichVuDatBanh.DatBanh](../BackEnd/BLL/KhachHang/UC06_DatBanh/DichVuDatBanh.cs). Giữ đúng thứ tự, cùng transaction; thiếu bánh hoặc lỗi lưu rollback tất cả. Hoàn tất ghi lịch sử ban đầu và dọn giỏ. |
| 3.27 / UC-06.1 | Control → `Banh.TimTheoMa` → `TonBanh.TinhSoKhaDung`; đủ tất cả mới → `TonBanh.GiuSoLuong` | [DichVuKiemTraVaGiuBanh](../BackEnd/BLL/KhachHang/UC06_DatBanh/DichVuKiemTraVaGiuBanh.cs). Khóa mã tăng dần, kiểm tra hết trước khi giữ bất kỳ mục nào. `GiuSoLuong` tăng lượng đang giữ, không giảm tồn vật lý. |
| 3.28 / UC-07.1 | BLL → `GioHang.TimTheoKhach` → BLL → `MucGioHang.LayTheoGio` → BLL → `GioHang.TinhTongTienTamTinh` | [DichVuGioHang.XemGio](../BackEnd/BLL/KhachHang/UC07_GioHang/DichVuGioHang.cs). BLL gọi trực tiếp lấy mục; giỏ nhận quan hệ nội bộ để tổng dùng đúng các mục vừa đọc. Không tạo giỏ khi xem. |
| 3.29 / UC-07.2 | BLL → `Banh.TimTheoMa` → `GioHang.TimTheoKhach` → `TonBanh.TinhSoKhaDung` → nếu hợp lệ mới `GioHang.ThemBanh` | `DichVuGioHang.ThemBanh`. BLL kiểm tra lượng thêm và tổng đã có trước lời gọi thêm. Domain vẫn tự bảo vệ bất biến, DAL kiểm tra điều kiện ghi đồng thời; không giữ tồn. |
| 3.30 / UC-07.3 | BLL → `MucGioHang.TimMuc` → `TonBanh.TinhSoKhaDung` → `MucGioHang.CapNhatSoLuong`; MucGioHang → `GioHang.TinhTongTienTamTinh` | `DichVuGioHang.DoiSoLuong` kiểm tra trước ghi, gắn quan hệ mục–giỏ bằng helper nội bộ. [MucGioHang.CapNhatSoLuong](../BackEnd/Domain/KhachHang/UC07_GioHang/MucGioHang.cs) gọi chính giỏ tính tổng sau cập nhật. |
| 3.31 / UC-07.4 | BLL → `GioHang.TimTheoKhach` → `MucGioHang.TimMuc` → `GioHang.XoaBanh` → `GioHang.TinhTongTienTamTinh` | `DichVuGioHang.XoaBanh` gọi trực tiếp đúng chuỗi. Web chỉ gửi DELETE sau xác nhận; hủy giữ nguyên giỏ. |

UC-08 bổ sung các đối chiếu:

| Hình / UC | Lời gọi nghiệp vụ trong sequence | Vị trí triển khai và kết quả đối chiếu |
|---|---|---|
| 3.32 / UC-08.1 | BLL → DonHang.TimTheoMaVaKhach → nếu đúng chủ mới LichSuDon.LayTheoDon | DichVuTheoDoiVaHuyDon.XemChiTiet; sau lịch sử đọc thêm ChiTietDon.LayTheoDon để đáp ứng đặc tả hiển thị bánh/giá/lượng. Danh sách dùng lại DonHang.LayTheoKhach đã có trong sơ đồ UC-14.1. |
| 3.33 / UC-08.2 | TimTheoMaVaKhach → ChiTietDon.LayTheoDon → nếu CHO_XAC_NHAN mới DonHang.HuyDon → TonBanh.HoanSoLuong → LichSuDon.GhiChuyenTrangThai | DichVuTheoDoiVaHuyDon.HuyDon; toàn bộ cùng transaction. UPDATE hủy kiểm tra lại trạng thái và chủ sở hữu, hoàn các mã bánh tăng dần, không tăng hiện có. Lỗi rollback cả lịch sử/đơn/tồn. |

Đã kiểm tra UC-08 với 38 yêu cầu HTTP (kể cả chuẩn bị dữ liệu), 11 trường hợp Web và kho theo dõi trên SQL thật. Thứ tự hủy hai bánh: TimDon → DocChiTiet → HuyDon → HoanSoLuong → HoanSoLuong → GhiLichSu. Chèn lỗi sau ghi lịch sử vẫn rollback tất cả. Nhân viên xác nhận giữa bước đọc và UPDATE hủy thì dừng trước hoàn tồn/lịch sử. Chi tiết file và điểm tích hợp tại [UseCaseMapping.md](UseCaseMapping.md#chuẩn-bị-tích-hợp-uc-08-với-các-uc-liên-quan).

Các nhãn `XuLy01()`, `XuLy03_2()`… trong sơ đồ là lời gọi tới đối tượng control; mã nguồn ánh xạ sang phương thức có tên nghiệp vụ như `DangNhap`, `CapNhatHoSo`. Domain giữ các tên/chữ ký nghiệp vụ theo sơ đồ lớp. Không tạo thêm lớp chỉ để trùng nhãn khái niệm.

## Chi tiết quan trọng

UC-09 đã đối chiếu trực tiếp ba hình:

| Hình | Thông điệp nghiệp vụ và mã triển khai |
|---|---|
| 3.34 / UC-09.1 | DichVuKetQuaGiaoHang.XemDanhSach → LanGiao.LayTheoNguoiGiao → DonHang.TimTheoMaId; thêm đọc snapshot chi tiết để hiển thị. Trống theo đặc tả. |
| 3.35 / UC-09.2 | TimLanGiao → TimTheoMaId → PhieuThuCOD.TimTheoLanGiao → nếu đúng phân công/đang giao/đủ tiền/chưa thu: LanGiao.GhiNhanGiaoThanhCong → PhieuThuCOD.TaoPhieuThu → DonHang.HoanThanh → TonBanh.ChotSoLuongBan → LichSuDon.GhiChuyenTrangThai. |
| 3.36 / UC-09.3 | TimLanGiao → TimTheoMaId → nếu đúng phân công/đang giao/có lý do: LanGiao.GhiNhanGiaoThatBai → DonHang.GhiNhanGiaoThatBai → LichSuDon.GhiChuyenTrangThai. Không thay tồn/thu COD. |

Khóa đơn/lần giao và đọc chi tiết/tồn trước khi ghi là phần kỹ thuật bổ sung đã được duyệt, không thay thế các thông điệp trên. Kho theo dõi SQL thật xác nhận ba thứ tự; lỗi sau lịch sử ở cả hai nhánh hoặc lỗi chốt bánh thứ hai rollback toàn bộ. Đạt 36 yêu cầu HTTP và 13 trường hợp Web riêng UC-09. Vị trí file/phương thức, API và điểm tích hợp sau ở [UseCaseMapping.md](UseCaseMapping.md#uc-09-đã-triển-khai).
UC-01 ngày 2026-11-30: tách ba trang Web theo tác nhân, tái sử dụng form/API. Chỉ đổi boundary và điều hướng sau kết quả xác thực; chuỗi TaiKhoan.TimTheoTen → KiemTraMatKhau → KiemTraHoatDong → LayVaiTro vẫn giữ nguyên theo hình 3.18, không thêm/sửa phương thức Domain. Đăng nhập mở đúng trang vai trò trả về, phiên trong bộ nhớ từng tài liệu/tab. Kiểm tra riêng KiemTraTrangTheoTacNhan.cjs xác minh cùng browser context đăng nhập ba vai trò độc lập, đăng xuất/reload một trang không đổi phiên các tab khác, liên kết cũ và quay về trang khách không mang phiên nhân viên.
UC-03.2 nhận DTO `YeuCauCapNhatHoSo` gồm liên hệ và `diaChi` tùy chọn (`maDiaChi`, người nhận, điện thoại, địa chỉ, đặt mặc định). Khi đã có địa chỉ, Web gửi địa chỉ đang chọn; request liên hệ cũ chưa gửi `diaChi` vẫn đi qua cập nhật địa chỉ mặc định/đầu tiên với giá trị hiện tại. Đường PUT địa chỉ cũ cũng đi qua luồng chung, giữ liên hệ hiện hành. Nếu khách chưa có địa chỉ, chỉ lưu liên hệ; tạo địa chỉ đầu tiên dùng phần mở rộng đã được duyệt.

Các helper `GioHang.NhanCacMuc` và `MucGioHang.GanGioHang` là `internal`, biểu diễn quan hệ đã có trong sơ đồ lớp, không thêm thuộc tính công khai hoặc cột DB. Chúng chuẩn bị dữ liệu trước khi ghi. Nhờ đó bước mục giỏ yêu cầu tính tổng sau cập nhật không phải mở kết nối khác để đọc dòng đang bị chính transaction giữ khóa. BLL vẫn đọc lại sau commit để trả dữ liệu mới; đây là bước bổ sung sau các thông điệp chính.

UC-05 không còn dùng `Banh.TimKiem` nội bộ để bỏ qua hai phương thức công khai. Kết hợp tên/danh mục dùng hai truy vấn rồi giao kết quả theo mã bánh. Phần danh mục cho các nút lọc vẫn đọc toàn bộ danh mục hoạt động, tách với việc xác nhận danh mục qua `TimTheoMa`.

## Kiểm tra phần bị ảnh hưởng

- UC-06/UC-06.1: 41 yêu cầu HTTP và 13 trường hợp Web; kiểm tra giữ lượng đồng thời, gửi lặp cùng mã, giá/giỏ thay đổi, snapshot, lỗi chi tiết thứ hai rollback cả giữ tồn/đơn/chi tiết/lịch sử/giỏ. Kho theo dõi SQL thật xác nhận đọc hết tồn → giữ tất cả → tạo đơn → chi tiết → tổng → hoàn tất. Xem [DatBanh.md](DatBanh.md).
- UC-03.2: `LoViSong.KiemThuThongTinCaNhan.dll --sequence` kiểm tra API lưu chung, sai chủ địa chỉ, dữ liệu địa chỉ sai, trùng liên hệ, thứ tự đọc/ghi và rollback. Kho theo dõi chèn lỗi trước lệnh địa chỉ nhưng lệnh liên hệ và rollback chạy trên SQL Server thật. `--web` kiểm tra form chung, đổi địa chỉ/mặc định, dữ liệu sau tải lại và lỗi form.
- UC-05: bộ kiểm tra riêng UC-05 gồm API, đầu vào Domain và bốn thứ tự truy vấn (tên → danh mục; danh mục → bánh; kết hợp; danh mục thiếu dừng sớm).
- UC-07: bộ kiểm tra API giỏ và Domain, gồm thêm/cộng/sửa/xóa, tổng, quyền sở hữu, quá tồn giữ dữ liệu cũ, cạnh tranh, lỗi lưu, bánh ngừng và tồn không đổi.
- Không chạy lại toàn bộ dự án hoặc các UC-01/UC-02/UC-04 không thay hành vi. Mỗi kiểm tra SQL dùng tiền tố riêng và tự dọn dữ liệu, không reset database.

Kết quả lần sửa này: build 0 lỗi/0 cảnh báo; UC-03.2 đạt 10 yêu cầu API, kiểm tra thứ tự commit/rollback và 12 trường hợp Web; UC-05 đạt 21 yêu cầu API, 2 điều kiện Domain và 4 kiểm tra thứ tự truy vấn; UC-07 đạt 16 trường hợp Domain và 38 yêu cầu API.

Quy tắc đối chiếu sequence đã được ghi vào [AGENTS.md](../AGENTS.md) để áp dụng cho các UC tiếp theo.

## UC-10: hình 3.37–3.39

Đã đọc trực tiếp ba hình và đối chiếu bên gọi/thứ tự/nhánh theo [bảng ánh xạ UC-10](DoiSoatCOD.md#sequence--lớpphương-thức):

- 3.37: BLL tra cứu → PhieuThuCOD.LayTheoKhoangNgay → DoiSoatCOD.TimTheoPhieu từng phiếu. Trống là trạng thái bình thường theo đặc tả/giải quyết mâu thuẫn đã chốt.
- 3.38: BLL nhân viên → PhieuThuCOD.TimTheoMa → DoiSoatCOD.TimTheoPhieu → GhiNhanBanGiao → TinhChenhLech. Đã bàn giao hoặc tiền không hợp lệ dừng trước ghi; thiếu/thừa vẫn ghi đúng thực tế.
- 3.39: BLL Admin → PhieuThuCOD.TimTheoMa → DoiSoatCOD.TimTheoPhieu → TinhChenhLech → CapNhatKetQua → NhatKyQuanTri.GhiNhatKy. Chưa bàn giao/phiên bản cũ không ghi; cập nhật và nhật ký cùng giao dịch.

Kiểm tra đúng UC-10: 43 HTTP, kho theo dõi thứ tự với SQL thật, chèn lỗi sau INSERT nhật ký chứng minh rollback hai bảng; 9 trường hợp Web và 8 trường hợp Windows Forms. Không chạy lại bộ kiểm tra toàn bộ UC.
