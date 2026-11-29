# Đối chiếu nhóm UC và giao diện

| UC | Chức năng | Vị trí giao diện |
|---|---|---|
| UC-01 | Đăng nhập | Web/DungChung/UC01_DangNhap; Desktop/DangNhap |
| UC-02 | Đăng ký | Web/KhachHang/UC02_DangKy |
| UC-03 | Thông tin cá nhân | Web/KhachHang/UC03_ThongTinCaNhan |
| UC-04 | Danh sách và chi tiết bánh | Web/KhachHang/UC04_XemBanh |
| UC-05 | Tìm kiếm và lọc bánh | Web/KhachHang/UC05_TimKiemBanh; có thể tích hợp UC-04 |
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
