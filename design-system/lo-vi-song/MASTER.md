# LÒ VI SÓNG — Hệ thống thiết kế giao diện

Chốt ngày 2026-11-29 theo yêu cầu của người dùng. Đây là nguồn chuẩn về giao diện, dùng cùng `Docs/DatabaseSchema.md` cho nghiệp vụ. Đọc file này trước khi mở rộng giao diện.

## Cơ sở thiết kế

- Đã áp dụng skill cục bộ UI UX Pro Max: `C:/Users/gauba/.codex/skills/.agents/skills/ui-ux-pro-max/SKILL.md`.
- Đã chạy truy vấn design-system cho bakery/storefront và hướng dẫn responsive forms/navigation. Chỉ tiếp thu các gợi ý phù hợp: ảnh sản phẩm rõ ràng, phân cấp thông tin, form có nhãn, điều hướng bàn phím, reduced motion và bố cục responsive.
- Bảng màu nâu/kem và phong cách mặc định do skill đề xuất được điều chỉnh theo yêu cầu hồng–trắng của người dùng. Không áp dụng Liquid Glass hoặc hiệu ứng nặng cho cửa hàng bánh.
- Tham khảo bố cục https://cailonuong.com/ ngày 2026-11-29: thanh điều hướng, banner, danh mục và các nhóm sản phẩm. Không sao chép logo, tên thương hiệu, mã nguồn hoặc hình ảnh của website này.
- Tên thương hiệu chính thức do người dùng cung cấp: **LÒ VI SÓNG**. Không sử dụng tên Mây Bakery trong các màn hình.

## Hướng thị giác

Một tiệm bánh sáng, ấm và nhẹ nhàng. Nền trắng, mảng hồng phấn, nút màu hồng đậm; chữ mận và nâu sẫm. Ảnh thật là điểm nhấn. Hero dành cho khách dùng chữ serif lớn, ảnh bánh tròn và bố cục thoáng. Màn hình vận hành dùng sans-serif, bảng rõ ràng và ít trang trí.

## Token màu

| Token CSS | Màu | Vai trò |
|---|---|---|
| --pink | #B33961 | CTA, giá, mục được chọn |
| --pink-dark | #912748 | Hover, chữ trên nền hồng nhạt |
| --pink-soft | #FBEAF0 | Mảng thương hiệu, mục menu đang chọn |
| --pink-light | #FFF5F7 | Nền phụ |
| --ink | #342A2D | Nội dung chính |
| --muted | #75666C | Nội dung phụ |
| --line | #EEDEE3 | Đường phân cách trang trí |
| --white | #FFFFFF | Bề mặt |
| --background | #FFFCFD | Nền trang |
| --green / --green-bg | #256B4D / #EDF6EF | Thành công, hoàn thành |
| --amber / --amber-bg | #8B5A1D / #FFF4E3 | Chờ xác nhận, cần kiểm tra |
| --red / --red-bg | #A3263B / #FFF0F0 | Thất bại, từ chối |
| --blue / --blue-bg | #385F8B / #EDF3FB | Đang chuẩn bị, đang giao |

Không chỉ dùng màu để truyền đạt trạng thái: luôn kèm nhãn. Màu border trang trí nhạt không thay thế border của ô nhập liệu; ô nhập có đường viền đậm hơn để nhận biết.

## Chữ, khoảng cách và thành phần

- Tiêu đề thương hiệu/khách hàng trên Web: Playfair Display. Nội dung Web: DM Sans; font dự phòng Segoe UI, Georgia. Windows Forms dùng Segoe UI và Segoe UI Semibold của Windows.
- Font và ảnh đã lưu cục bộ trong FrontEnd/Web/Assets để preview không phụ thuộc CDN.
- Khoảng cách theo nhịp 4/8 px; gutter desktop 48–80 px, mobile 16 px. Nội dung khách tối đa 1280 px.
- Bo góc panel 18 px; input/nút 9–10 px. Shadow nhẹ. Không dùng glass, gradient nhiều màu hoặc emoji làm icon chức năng.
- Icon SVG đồng nhất, stroke khoảng 1.65. Logo vector biểu tượng lò được vẽ riêng.
- CTA chính hồng đậm; CTA phụ viền nhẹ. Hộp thoại có tên, nút đóng, hủy và focus; Escape đóng hộp thoại.
- Input phải có label thật, thông báo lỗi tại form và giữ dữ liệu khi lỗi. Không ghi mật khẩu vào localStorage.
- Danh sách có trạng thái rỗng. Nút không hợp lệ dùng disabled, ví dụ bánh hết hàng hoặc khoản COD chưa bàn giao.
- Empty state: biểu tượng trang trí nằm trong `.empty-illustration`; nút cao 46 px, icon trong nút 19 px và không có margin riêng. Không dùng selector `.empty .icon` để phóng to tất cả icon con.
- Bảng WinForms: chia cột theo nội dung. Tên/liên hệ có chiều rộng tối thiểu và hàng tự giãn khi cần; cột số lượng, tiền, thao tác có độ rộng riêng. Tooltip và màn hình chi tiết bổ sung cho dữ liệu dài. Header không được xuống dòng rồi bị cắt.
- Báo cáo: bố trí nhóm chọn ngày riêng; các trạng thái dùng hàng gọn điều chỉnh theo viewport. Không dùng chiều cao hàng 60 px cho mọi bảng thống kê ngắn.

## Responsive và khả năng truy cập

- Kiểm tra các mốc 375, 768, 1024, 1440 px và điện thoại ngang.
- Grid bánh: 4 cột desktop, 2 cột tablet/mobile. Ảnh giữ tỷ lệ, không kéo dài theo thuộc tính height HTML.
- Web nhân viên chuyển sidebar thành điều hướng ngang khi nhỏ. Bảng dữ liệu cuộn trong vùng bảng, không làm toàn trang tràn ngang.
- Giao hàng ưu tiên một cột, địa chỉ rõ, số tiền COD nổi bật, nút thao tác dễ chạm.
- Desktop Admin là **ứng dụng C# Windows Forms .NET 8** theo xác nhận của người dùng, project `FrontEnd/Desktop/LoViSong.Desktop.csproj`. Không dùng HTML/WebView cho giao diện quản lý. Các Form/UserControl dùng dữ liệu mẫu để xem thiết kế, chưa nối API.
- Focus ring tương phản; skip link đến nội dung chính. Icon trang trí có aria-hidden; nút icon có tên truy cập.
- Toast dùng vùng role=status; lỗi form dùng role=alert. Tôn trọng prefers-reduced-motion.
- Tương phản chữ thường mục tiêu >=4.5:1. Không sử dụng hồng nhạt làm màu chữ trên nền trắng.

## Ranh giới bản thiết kế

Web dùng HTML/CSS/JavaScript, các UC chưa triển khai dùng dữ liệu nghiệp vụ giả và localStorage riêng `lo-vi-song-design-v1`. Windows Forms dùng dữ liệu nghiệp vụ mẫu trong bộ nhớ. UC-01 của hai giao diện, UC-02, UC-03, UC-04, UC-05 và UC-07 trên Web đã nối API; phiên chỉ giữ trong bộ nhớ và vai trò lấy từ BackEnd. Hồ sơ UC-03 phải hiển thị dữ liệu thật, có trạng thái tải/lỗi/thử lại và danh sách địa chỉ rỗng khi chưa có, không điền khách hoặc địa chỉ mẫu. Thanh chọn giao diện không cấp quyền hoặc thay thế kiểm tra quyền tại API. Xem `Docs/DangNhap.md` và `Docs/ThongTinCaNhan.md`.

Người dùng đã chốt phí giao cố định 25.000 đồng mỗi đơn cho UC-06 ngày 2026-11-30; BackEnd tính và trả tổng COD. Những màn hình chưa nối API vẫn dùng dữ liệu trình diễn.

Ảnh minh họa từ Unsplash; danh sách nguồn ghi trong `Docs/GiaoDien/README.md`. Không dùng ảnh thay cho cam kết về mẫu bánh thương mại chính thức.

Nếu có file trong `pages/` thì quy tắc trang đó ưu tiên phần tương ứng của Master. Các quyết định nghiệp vụ vẫn tuân theo `Docs/DatabaseSchema.md`.

Giỏ UC-07 lưu theo khách đăng nhập trong SQL Server, không dùng giỏ mẫu/localStorage. Nút thêm trên menu/chi tiết gọi API; form số lượng và xác nhận xóa dùng chung hệ thống hồng–trắng. Giỏ hợp lệ nối UC-06 thật: người nhận/địa chỉ, tóm tắt tiền từ BackEnd, xác nhận COD và kết quả đơn. Xem `Docs/GioHang.md` và `Docs/DatBanh.md`.
