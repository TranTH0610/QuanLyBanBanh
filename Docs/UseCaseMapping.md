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

Domain, BLL, API, Contracts, Web và ApiClients đặt trong `KhachHang/UC07_GioHang` của từng tầng. `GioHang` và `MucGioHang` giữ thuộc tính/phương thức chung file đúng sơ đồ. Dùng lại `KhachHang` UC-02 và bánh UC-04; DAL dùng chung. Xem/thêm/sửa/xóa giỏ thật theo JWT khách hàng, không giữ tồn và chưa tạo đơn UC-06. Xem [GioHang.md](GioHang.md).

## UC-05 đã triển khai

API, BLL, Contracts/Requests, Web và ApiClients nằm trong `KhachHang/UC05_TimKiemBanh` của từng tầng. Domain bổ sung hai phương thức ngay trong Banh.cs thuộc UC-04, DAL dùng lại KhoBanh. Tìm tên/lọc danh mục tại BackEnd, kết hợp hai điều kiện và dùng lại phản hồi/thẻ bánh UC-04; xem [TimKiemBanh.md](TimKiemBanh.md).

## Đối chiếu sequence bắt buộc

Đã sửa thứ tự/bên gọi UC-03.2, UC-05 và UC-07 theo các hình sequence. Bảng ánh xạ từng UC, ngoại lệ đã được chốt và kiểm tra nằm tại [DoiChieuSoDoTuanTu.md](DoiChieuSoDoTuanTu.md). Quy tắc áp dụng UC tiếp theo được lưu trong AGENTS.md.
