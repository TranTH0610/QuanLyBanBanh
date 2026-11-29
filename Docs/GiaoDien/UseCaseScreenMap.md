# Đối chiếu Use Case và giao diện

Nguồn: đặc tả UC trong tài liệu nhóm và các quyết định đã thống nhất trong DatabaseSchema.md. Thương hiệu LÒ VI SÓNG. Bảng này mô tả thiết kế và các thao tác mẫu; không có API hoặc xác thực sản xuất.

## Khách hàng trên Web

| UC | Màn hình hoặc phần giao diện | Thao tác và điều kiện |
|---|---|---|
| UC-01 | #login | Form đăng nhập dùng chung; có ngữ cảnh vai trò. Prototype mở phiên mẫu, không xác thực thật |
| UC-02 | #register | Họ tên, số điện thoại, tên đăng nhập, mật khẩu, email tùy chọn; không tự cấp quyền nội bộ |
| UC-03.1 | #profile | Hồ sơ và địa chỉ giao mặc định của khách mẫu |
| UC-03.2 | #profile | Chỉnh thông tin liên hệ; không ghi đè snapshot đơn cũ |
| UC-04.1 | #home, #menu | Danh sách bánh với ảnh, giá và lượng còn khả dụng |
| UC-04.2 | #product/{id} | Thông tin bánh, số lượng muốn thêm; hết hàng thì vô hiệu hóa đặt mua |
| UC-05.1 | #menu?q=... | Tìm tên bánh; trạng thái không có kết quả |
| UC-05.2 | #menu?category=... | Lọc danh mục; kết hợp từ khóa và sắp xếp giá |
| UC-06 | #checkout | Người nhận, điện thoại, địa chỉ, ghi chú, phí giao và tổng COD; chỉ tiền mặt khi nhận |
| UC-06.1 | Xử lý bên trong checkout | Kiểm tra lại tất cả số lượng và giữ bánh khi tạo đơn mẫu; không có màn hình riêng |
| UC-07.1 | #cart | Xem bánh đã chọn và tổng tiền tạm tính |
| UC-07.2 | Nút thêm ở menu/chi tiết | Kiểm tra lượng khả dụng; thêm vào giỏ chưa giữ hàng |
| UC-07.3 | Bộ tăng/giảm trong giỏ | Số nguyên dương, không vượt khả dụng |
| UC-07.4 | Nút xóa trong giỏ | Xóa mục giỏ và tính lại tổng |
| UC-08.1 | #orders và hộp chi tiết | Chỉ đơn của khách mẫu, snapshot nhận hàng và lịch sử trạng thái |
| UC-08.2 | Nút Hủy đơn và hộp xác nhận | Chỉ hiện khi CHO_XAC_NHAN; hủy sang DA_HUY, giải phóng lượng giữ |

## Nhân viên cửa hàng trên Web

| UC | Màn hình hoặc phần giao diện | Thao tác và điều kiện |
|---|---|---|
| UC-01 | #login?role=staff | Form đăng nhập mẫu theo vai trò nhân viên |
| UC-10.1 | #staff/cod | Khoản COD của đơn hoàn thành, tiền thu, tiền bàn giao và kết quả |
| UC-10.2 | Hộp Nhận tiền trong #staff/cod | Xác nhận đã nhận tiền; nhập số thực nhận; không ghi trùng; chênh lệch vẫn được ghi nhận |
| UC-13.1 | #staff/orders | Danh sách đơn, tìm mã/tên/điện thoại và lọc trạng thái; mở chi tiết |
| UC-13.2 | Chi tiết đơn chờ | Xác nhận hoặc từ chối có lý do; TU_CHOI được phân biệt với DA_HUY; không giữ tồn lần hai |
| UC-13.3 | Chi tiết đơn đã xác nhận | Bắt đầu lấy bánh thành phẩm/đóng gói; hiển thị Đang chuẩn bị tương ứng DANG_LAM |
| UC-13.4 | Hộp Phân công & bàn giao | Chọn người giao hoạt động và xác nhận đã bàn giao; chuyển DANG_GIAO |
| UC-13.5 | Chi tiết đơn giao thất bại | Phân công lại trên cùng đơn; hoặc xử lý trả bánh, phân biệt còn bán được và hư hỏng |
| UC-14.1 | #staff/customers | Tra cứu và xem lịch sử khách; không có thao tác chỉnh hồ sơ hoặc khóa |
| UC-15.4 | #staff/stock | Hiện có, đang giữ, khả dụng; không có thao tác điều chỉnh |

Phương án trả bánh trong prototype phân biệt toàn bộ bánh còn bán được hoặc toàn bộ đã hư. Trường hợp tình trạng từng bánh khác nhau cần được triển khai chi tiết khi làm nghiệp vụ thật, không được coi lựa chọn minh họa này là quy tắc dữ liệu mới.

## Người giao hàng trên Web

| UC | Màn hình hoặc phần giao diện | Thao tác và điều kiện |
|---|---|---|
| UC-01 | #login?role=driver | Form đăng nhập mẫu theo vai trò người giao |
| UC-09.1 | #driver | Chỉ đơn được phân công cho người giao mẫu; địa chỉ, liên hệ, lần giao và số COD |
| UC-09.2 | Hộp Đã giao & thu đủ COD | Xác nhận đã giao, nhập số đã thu; khác tổng COD thì báo lỗi; hoàn thành tạo phiếu thu và chốt tồn mẫu |
| UC-09.3 | Hộp Giao thất bại | Bắt buộc lý do; không tạo phiếu thu, không cộng doanh thu |

## Quản lý trong Windows Forms

| UC | Lớp màn hình | Thao tác và điều kiện |
|---|---|---|
| UC-01 | DangNhap/FrmDangNhap.cs | Cửa sổ đăng nhập quản lý; nút vào bản mẫu, chưa xác thực thật |
| UC-10.1 | Admin/UC10_DoiSoatCOD/UcDoiSoat.cs | Tra cứu COD bằng mã/người giao và tình trạng bàn giao |
| UC-10.3 | UcDoiSoat và EditorDialog | Chỉ kiểm tra khi đã có tiền bàn giao; chênh lệch cần hướng xử lý; không sửa số thu hoặc tính lại doanh thu |
| UC-11.1 | Admin/UC11_QuanLyNhanVien/UcNhanVien.cs | Danh sách nhân viên và người giao, tìm kiếm |
| UC-11.2 | Hộp tạo tài khoản trong UcNhanVien | Họ tên, điện thoại, tên đăng nhập, vai trò và mật khẩu mẫu; không lưu mật khẩu |
| UC-11.3 | Hộp cập nhật / xác nhận khóa trong UcNhanVien | Cập nhật hồ sơ và khóa/mở; lịch sử được giữ |
| UC-12.1 | Admin/UC12_BaoCaoThongKe/UcBaoCao.cs | Khoảng ngày và bảng số đơn theo trạng thái |
| UC-12.2 | UcBaoCao | COD từ đơn hoàn thành có phiếu thu; theo thời điểm thu; không phụ thuộc đối soát |
| UC-12.3 | UcBaoCao | Xếp bánh theo số lượng đã bán của đơn hoàn thành trong kỳ |
| UC-14.1 | Admin/UC14_QuanLyKhachHang/UcKhachHang.cs | Danh sách, hồ sơ, lịch sử mua hàng của khách |
| UC-14.2 | Hộp khóa/mở trong UcKhachHang | Khóa cần lý do; giữ hồ sơ và lịch sử |
| UC-15.1 | Admin/UC15_QuanLyBanh/UcQuanLyBanh.cs | Form thêm tên, danh mục, giá, tồn ban đầu, mô tả, ảnh mẫu và trạng thái |
| UC-15.2 | Hộp cập nhật / ngừng bán trong UcQuanLyBanh | Sửa thông tin hoặc ngừng bán; không sửa snapshot đơn cũ |
| UC-15.3 | Admin/UC15_QuanLyBanh/UcTonBanh.cs | Điều chỉnh tăng/giảm có lý do, không giảm hiện có dưới lượng giữ |

Màn hình UcTongQuan là lối vào tổng hợp dữ liệu báo cáo UC-12, không thêm một nghiệp vụ quản trị đơn hàng cho Admin. Các lớp cửa sổ và điều khiển có vị trí tương đối dưới FrontEnd/Desktop.

## Những việc còn thuộc giai đoạn triển khai

Kết nối API, xác thực/phân quyền phía máy chủ, lưu mật khẩu băm, upload ảnh thật, đồng bộ Web–WinForms, transaction giữ tồn/đơn/COD, xử lý cạnh tranh và thử lại an toàn chưa được hiện thực trong bản thiết kế. Đừng dùng prototype như hệ thống vận hành thật. Tên bảng, kiểu dữ liệu và quy tắc chuẩn xem DatabaseSchema.md.
