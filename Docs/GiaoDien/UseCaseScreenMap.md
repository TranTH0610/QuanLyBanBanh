# Đối chiếu Use Case và giao diện

Nguồn: đặc tả UC trong tài liệu nhóm và các quyết định đã thống nhất trong DatabaseSchema.md. Thương hiệu LÒ VI SÓNG. UC-01–UC-15 đã nối API; Tổng quan dùng cùng nguồn báo cáo UC-12. Xem [UseCaseMapping.md](../UseCaseMapping.md) về điểm tích hợp và vị trí các lớp dùng chung.

## Khách hàng trên Web

| UC | Màn hình hoặc phần giao diện | Thao tác và điều kiện |
|---|---|---|
| UC-01 | KhachHang/TrangKhachHang.html#login | Form/API dùng chung; sau xác thực mở đúng trang vai trò, phiên trong từng tài liệu/tab |
| UC-02 | #register | Gọi API: họ tên, điện thoại, tên đăng nhập, mật khẩu và xác nhận, email tùy chọn; chỉ tạo khách hàng |
| UC-03.1 | #profile | Gọi API đọc hồ sơ và toàn bộ địa chỉ của khách đang đăng nhập |
| UC-03.2 | #profile | Lưu liên hệ + địa chỉ đang chọn bằng một PUT; thêm địa chỉ mới và chọn mặc định; giữ snapshot đơn cũ |
| UC-04.1 | #home, #menu | Gọi API công khai: bánh, danh mục, giá và khả dụng thật; có tải/lỗi/trống |
| UC-04.2 | #product/{id} | Chi tiết thật; bánh tạm ngừng báo không khả dụng, hết hàng vẫn xem được; thêm vào giỏ thật qua UC-07 |
| UC-05.1 | #menu?q=... | API tìm tên Unicode, từ khóa trống trả mặc định; có trạng thái không có kết quả |
| UC-05.2 | #menu?category={maDanhMuc} | API lọc theo mã, kết hợp từ khóa; bỏ lọc; giữ sắp xếp giá tại Web |
| UC-06 | #checkout; #checkout?maDon=... | API thật: người nhận, chọn/nhập địa chỉ, ghi chú, phí cố định 25.000đ và tổng COD do BackEnd tính; xác nhận và kết quả đơn |
| UC-06.1 | Xử lý bên trong checkout | BackEnd kiểm tra hết các mục rồi giữ bánh trong cùng transaction tạo đơn; lỗi rollback, không có màn hình riêng |
| UC-07.1 | #cart | API đọc giỏ theo khách đang đăng nhập và tổng tạm tính thật |
| UC-07.2 | Nút thêm ở menu/chi tiết | API kiểm tra tổng số lượng và giá hiện hành; chưa giữ hàng |
| UC-07.3 | Form số lượng trong giỏ | API lưu số nguyên dương, không vượt khả dụng; lỗi giữ nguyên dữ liệu |
| UC-07.4 | Nút xóa trong giỏ | Xác nhận rồi API xóa mục của chủ phiên và tính lại tổng |
| UC-08.1 | #orders; #orders?maDon=... | API thật, chỉ đơn của chủ phiên; lọc trạng thái, snapshot nhận hàng/giá và lịch sử; tải/lỗi/trống/thử lại |
| UC-08.2 | Nút Hủy đơn và hộp xác nhận | API thật; chỉ CHO_XAC_NHAN; lý do mặc định có thể sửa; hủy/hoàn lượng giữ/lịch sử cùng transaction, kiểm tra lại trạng thái lúc ghi |

## Nhân viên cửa hàng trên Web

| UC | Màn hình hoặc phần giao diện | Thao tác và điều kiện |
|---|---|---|
| UC-01 | NhanVien/TrangNhanVien.html#login | Form/API dùng chung; trang nhân viên riêng, không hiển thị đăng nhập ở tab khách/giao hàng |
| UC-10.1 | #staff/cod | Khoản COD của đơn hoàn thành, tiền thu, tiền bàn giao và kết quả |
| UC-10.2 | Hộp Nhận tiền trong #staff/cod | Xác nhận đã nhận tiền; nhập số thực nhận; không ghi trùng; chênh lệch vẫn được ghi nhận |
| UC-13.1 | #staff/orders | Mặc định nhóm Đơn đang xử lý (chờ xác nhận, đã xác nhận, đang chuẩn bị, đang giao); tìm mã/tên/điện thoại và lọc riêng; giữ bộ lọc khi cập nhật dòng |
| UC-13.2 | Dòng đơn chờ / Chi tiết | Xác nhận ngay trên dòng; từ chối có lý do trong chi tiết; TU_CHOI được phân biệt với DA_HUY; không giữ tồn lần hai |
| UC-13.3 | Dòng đơn đã xác nhận / Chi tiết | Nút Bắt đầu chuẩn bị; hiển thị Đang chuẩn bị tương ứng DANG_LAM |
| UC-13.4 | Hộp Phân công & bàn giao | Chọn người giao hoạt động và xác nhận đã bàn giao; chuyển DANG_GIAO |
| UC-13.5 | Chi tiết đơn giao thất bại | Phân công lại trên cùng đơn; hoặc xử lý trả bánh, phân biệt còn bán được và hư hỏng |
| UC-14.1 | #staff/customers | Tra cứu và xem lịch sử khách; không có thao tác chỉnh hồ sơ hoặc khóa |
| UC-15.4 | #staff/stock | API thật theo tên/mã/danh mục; hiện có, đang giữ, khả dụng và cảnh báo; chỉ đọc |

UC-13 đã nối API thật. Trả bánh kiểm kê số hư theo từng loại, chỉ hủy sau xác nhận đã nhận/kiểm tra; hoàn lượng giữ và loại phần hư cùng giao dịch. Có ghi hướng xử lý khi đơn vẫn GIAO_THAT_BAI theo phương án người dùng đã duyệt. Xem [ánh xạ UC-13](../UseCaseMapping.md#uc-13-đã-triển-khai).

## Người giao hàng trên Web

| UC | Màn hình hoặc phần giao diện | Thao tác và điều kiện |
|---|---|---|
| UC-01 | NguoiGiaoHang/TrangGiaoHang.html#login | Form/API dùng chung; trang giao hàng riêng, chỉ nhận phiên của tài liệu/tab này |
| UC-09.1 | TrangGiaoHang.html#driver và hộp chi tiết | API thật, chỉ phân công thuộc chủ phiên; snapshot địa chỉ/bánh/giá/COD, lọc từng kết quả lần giao; tải/lỗi/trống/thử lại |
| UC-09.2 | Hộp Đã giao & thu đủ COD | API thật, nhập số thực thu + xác nhận thực tế; cùng transaction kết quả/phiếu thu/hoàn thành/chốt tồn/lịch sử; chống xử lý lặp |
| UC-09.3 | Hộp Giao thất bại | API thật, bắt buộc lý do; ghi kết quả/đơn/lịch sử cùng transaction, giữ tồn, không tạo phiếu thu |

## Quản lý trong Windows Forms

| UC | Lớp màn hình | Thao tác và điều kiện |
|---|---|---|
| UC-01 | DangNhap/UC01_DangNhap/FrmDangNhap.cs | Gọi API; chỉ ADMIN được mở cửa sổ quản lý |
| UC-10.1 | Admin/UC10_DoiSoatCOD/UcDoiSoat.cs | Tra cứu COD bằng mã/người giao và tình trạng bàn giao |
| UC-10.3 | UcDoiSoat và FrmKiemTraCOD | API thật; chỉ kiểm tra khi đã bàn giao, bắt buộc hướng xử lý khi lệch/đang xử lý, giữ tiền gốc, kiểm tra phiên bản và lưu nhật ký |
| UC-11.1 | Admin/UC11_QuanLyNhanVien/UcNhanVien.cs | Danh sách nhân viên và người giao, tìm kiếm |
| UC-11.2 | FrmNhanVien | API thật tạo tài khoản/hồ sơ/nhật ký, mật khẩu băm; hai vai trò nhân viên/người giao |
| UC-11.3 | FrmNhanVien / xác nhận khóa trong UcNhanVien | API thật sửa hồ sơ/đổi vai trò/khóa/mở, chặn khi còn phân công đang giao, giữ lịch sử |
| UC-12.1 | Admin/UC12_BaoCaoThongKe/UcBaoCao.cs | API thật; số đơn theo ngày tạo, đủ tám trạng thái; kỳ trống hiển thị 0 |
| UC-12.2 | UcBaoCao | API thật; đơn hoàn thành thu đủ COD, theo ngày thu; không cộng trùng hoặc phụ thuộc đối soát |
| UC-12.3 | UcBaoCao | API thật; theo ngày thu đủ COD; giữ bánh ngừng bán và doanh số theo giá snapshot |
| UC-14.1 | Admin/UC14_QuanLyKhachHang/UcKhachHang.cs | Danh sách, hồ sơ, lịch sử mua hàng của khách |
| UC-14.2 | Hộp khóa/mở trong UcKhachHang | Khóa cần lý do; giữ hồ sơ và lịch sử |
| UC-15.1 | Admin/UC15_QuanLyBanh/UcQuanLyBanh.cs | API thật: tên, danh mục, giá, tồn ban đầu, mô tả, đường dẫn ảnh và trạng thái |
| UC-15.2 | FrmBanh mở từ UcQuanLyBanh | API thật sửa thông tin, ngừng/mở bán; không sửa snapshot đơn cũ |
| UC-15.3 | Admin/UC15_QuanLyBanh/UcTonBanh.cs | API thật tăng/giảm có lý do; không thiếu lượng giữ; hai nhật ký cùng transaction |

Màn hình UcTongQuan là lối vào tổng hợp dữ liệu báo cáo UC-12, không thêm một nghiệp vụ quản trị đơn hàng cho Admin. Các lớp cửa sổ và điều khiển có vị trí tương đối dưới FrontEnd/Desktop.

## Những việc còn thuộc giai đoạn triển khai

UC-01–UC-15 dùng API và database thật. UC-15 nhận đường dẫn ảnh/URL, chưa có upload tệp ảnh. Tổng quan đọc báo cáo thật cho 7 ngày gần nhất. Các nhánh và giới hạn đã kiểm tra được ghi trong UseCaseMapping.md. Tên bảng, kiểu dữ liệu và quy tắc chuẩn xem DatabaseSchema.md.
