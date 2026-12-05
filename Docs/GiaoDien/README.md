# Thiết kế giao diện LÒ VI SÓNG

Bản thiết kế ngày 2026-11-29 dựa trên các Use Case của tài liệu nhóm và các quyết định đã chốt trong `Docs/DatabaseSchema.md`.

**Phân chia nền tảng:** khách hàng, nhân viên cửa hàng và người giao hàng dùng Web. **Quản lý dùng ứng dụng C# Windows Forms**, project `FrontEnd/Desktop/LoViSong.Desktop.csproj`, không phải trang quản trị Web hoặc WebView.

## Xem và chạy

### Web

Tại thư mục gốc, chạy:

```powershell
powershell -ExecutionPolicy Bypass -File FrontEnd/StartPreview.ps1
```

Lệnh trên chỉ cho phép thực thi script khởi động trong tiến trình này, không thay đổi execution policy toàn máy. Cần Node.js trên PATH hoặc runtime Node đi kèm Codex đã có trên máy hiện tại. Không cần npm install.

- Khách hàng: http://127.0.0.1:4173/Web/KhachHang/TrangKhachHang.html
- Nhân viên: http://127.0.0.1:4173/Web/NhanVien/TrangNhanVien.html
- Người giao hàng: http://127.0.0.1:4173/Web/NguoiGiaoHang/TrangGiaoHang.html

Ba trang HTML riêng dùng chung mã form/API UC-01. Phiên chỉ nằm trong bộ nhớ từng tài liệu/tab; đăng nhập/đăng xuất ở trang nhân viên không thay phiên tab khách hoặc giao hàng. Liên kết đổi tác nhân tải trang riêng; không mang token theo URL hoặc localStorage/sessionStorage. Đăng nhập ở bất kỳ form nào vẫn chuyển sang trang đúng vai trò API trả về. Tải lại toàn bộ trang cần đăng nhập lại như chính sách phiên hiện có. URL cũ #staff/#driver được chuyển sang trang tương ứng.

UC-01–UC-15 đã nối API thật; người giao xử lý phân công qua UC-09, nhân viên xử lý đơn và nhận COD trên Web, Admin đối soát, quản lý nhân viên và xem báo cáo trong Windows Forms. Thanh chọn giao diện không cấp quyền: phải đăng nhập đúng vai trò API trả về. UC-14 cho nhân viên tra cứu khách và Admin khóa/mở tài khoản. UC-15 đã nối thêm/sửa/ngừng/mở bánh, điều chỉnh tồn trên WinForms và tra cứu tồn trên Web; Tổng quan dùng chung API báo cáo UC-12, mặc định 7 ngày gần nhất. Xem [cấu hình đăng nhập](../DangNhap.md) và [ánh xạ UC-13](../UseCaseMapping.md#uc-13-đã-triển-khai).

### Windows Forms

Mở **QuanLyBanBanh.sln** bằng Visual Studio, đặt **LoViSong.Desktop** làm Startup Project rồi chạy F5. Cần workload .NET desktop development và .NET 8.

Hoặc từ thư mục gốc:

```powershell
dotnet run --project FrontEnd/Desktop/LoViSong.Desktop.csproj
```

Có thể chạy `FrontEnd/Desktop/StartDesktop.ps1`. Cửa sổ đăng nhập gọi API UC-01 và chỉ mở quản lý với tài khoản ADMIN. Ứng dụng dùng native Form, UserControl, DataGridView, TextBox, ComboBox, DateTimePicker và các hộp thoại C#, không nhúng HTML.

## Hướng thiết kế và nguồn tham khảo

- Thương hiệu: **LÒ VI SÓNG**, do người dùng cung cấp.
- Màu chính hồng đậm #B33961, hồng phấn #FBEAF0, nền trắng, chữ nâu mận #342A2D.
- Bố cục khách tham khảo [Cái Lò Nướng](https://cailonuong.com/): banner, danh mục và nhóm sản phẩm. Không sao chép logo, nội dung thương hiệu hoặc mã nguồn của website mẫu.
- Đã sử dụng skill UI UX Pro Max cài trên máy, chạy tra cứu design-system cho bakery và kiểm tra UX responsive, input, focus, semantic controls, reduced motion. Bảng màu mặc định của skill được thay theo yêu cầu hồng–trắng.
- Quy tắc chi tiết: [Design System Master](../../design-system/lo-vi-song/MASTER.md).
- Quy tắc dữ liệu và nghiệp vụ: [DatabaseSchema.md](../DatabaseSchema.md).
- [Đối chiếu đầy đủ UC với màn hình](UseCaseScreenMap.md).

Web ưu tiên ảnh bánh và khoảng thở. Nhân viên ưu tiên tra cứu và các hành động theo trạng thái. Giao hàng ưu tiên màn hình điện thoại, địa chỉ và số COD. Windows Forms ưu tiên sidebar, bảng và thao tác quản trị, sử dụng Segoe UI và cùng token màu với Web.

## Các ảnh xem trước

Bổ sung kiểm tra DPI 125% ngày 04/12/2026: tiêu đề chung trước đây cao cố định 38px trong khi chữ cần 46px. `DesignPage` nay đo chiều cao chữ theo DPI, bố trí lại mô tả bên dưới; thẻ chỉ số kiểm tra cả chiều cao và chiều rộng khi co chữ. Đã kiểm tra lại đúng ba trang Tổng quan/Nhân viên/Khách hàng bằng HTTP giả lập, không đổi dữ liệu. Cần đóng Desktop rồi chạy `dotnet run` để biên dịch và mở bản mới; cửa sổ đang chạy không tự cập nhật.

Chỉnh chữ Desktop ngày 04/12/2026: Tổng quan cuộn toàn bộ nội dung để bảng trạng thái không bị ép còn mỗi tiêu đề; cửa sổ hẹp xếp biểu đồ và bảng bán chạy thành hai hàng. Tên bánh dài rút gọn kèm tooltip đầy đủ. Cột vai trò nhân viên đủ rộng và không ngắt chữ; bộ lọc trạng thái khách hàng chừa đủ vùng chữ/nút xổ xuống. Kiểm tra riêng ba trang bằng HTTP giả lập ở cửa sổ 1360×850 và 1120×700, gồm thu nhỏ/phóng rộng, không gọi nghiệp vụ ghi hoặc thay database.

- [Web khách hàng](Previews/Web-KhachHang.png)
- [Web nhân viên](Previews/Web-NhanVien.png)
- [Web giao hàng](Previews/Web-GiaoHang.png)
- [Web trên điện thoại](Previews/Web-Mobile.png)
- [Giỏ hàng trống đã chỉnh lại](Previews/Web-GioHangTrong.png)
- [Windows Forms khách hàng](Previews/winforms-customers.png)
- [Windows Forms báo cáo](Previews/winforms-reports.png)
- [Windows Forms tổng quan](Previews/winforms-overview.png)
- [Windows Forms quản lý bánh](Previews/winforms-cakes.png)
- [Windows Forms đăng nhập](Previews/winforms-login.png)
- [Windows Forms điều chỉnh tồn](Previews/winforms-stock-dialog.png)

## Cấu trúc mã giao diện

```text
FrontEnd/
├── Web/
│   ├── index.html
│   ├── Assets/                       Ảnh và font cục bộ
│   ├── DungChung/
│   │   ├── app.js                    Router và sự kiện UI
│   │   ├── components.js             Thành phần, SVG, modal, toast
│   │   ├── store.js                  Dữ liệu trình diễn và thao tác mẫu
│   │   └── ui.css                    Token màu và responsive
│   ├── KhachHang/views.js            Các màn hình khách hàng
│   └── NoiBoDungChung/operations.js  Màn hình nhân viên và giao hàng
├── Desktop/
│   ├── LoViSong.Desktop.csproj
│   ├── Program.cs
│   ├── DangNhap/UC01_DangNhap/FrmDangNhap.cs
│   ├── Admin/FrmQuanLy.cs
│   ├── Admin/UcTongQuan.cs
│   ├── Admin/UC10_DoiSoatCOD/
│   ├── Admin/UC11_QuanLyNhanVien/
│   ├── Admin/UC12_BaoCaoThongKe/
│   ├── Admin/UC14_QuanLyKhachHang/
│   ├── Admin/UC15_QuanLyBanh/
│   └── DungChung/                    Theme, editor, dữ liệu mẫu
└── preview.mjs                       HTTP server chỉ phục vụ FrontEnd
```

Các thư mục UC đã khởi tạo vẫn giữ để tách module khi triển khai thật. Trong prototype, các màn hình dùng chung được gom trong các file view để tránh lặp. Không tạo bản sao các lớp Domain cho từng tác nhân.

Các form Windows Forms được dựng bằng C#; các lớp hỗ trợ nằm ở DungChung. Chúng chưa có file .Designer.cs để chỉnh bằng kéo thả. Nếu chuyển sang thiết kế kéo thả, giữ bố cục, màu sắc, vai trò và điều kiện UC đã ghi ở đây.

## Phạm vi đang hoạt động

- Web: tìm/lọc bánh, xem chi tiết, thêm/đổi/xóa giỏ, đăng nhập/đăng ký mẫu, đặt đơn, giữ số lượng mẫu, hủy khi chờ xác nhận, hồ sơ và lịch sử đơn.
- Nhân viên: xác nhận/từ chối, chuẩn bị, phân công giao, xử lý thất bại, tra cứu tồn/khách và nhận bàn giao COD. Không có nút chỉnh tồn hoặc khóa khách trong giao diện nhân viên.
- Người giao: chỉ hiển thị đơn của người giao mẫu; không cho hoàn thành nếu thu thiếu COD; báo thất bại cần lý do.
- Windows Forms: thêm/sửa/ngừng bán bánh, thay đổi tồn có lý do và kiểm tra lượng giữ; tạo/sửa/khóa nhân viên; xem/khóa/mở khách; kiểm tra chênh lệch COD; lọc báo cáo theo ngày.

**Ranh giới:** UC-01 đăng nhập, UC-02 đăng ký, UC-03 hồ sơ/địa chỉ, UC-04 xem bánh, UC-05 tìm kiếm, UC-06 đặt bánh, UC-07 giỏ hàng và UC-08 theo dõi/hủy đơn đã gọi API thật. Xem [GioHang.md](../GioHang.md): giỏ thật không giữ tồn; [UC-06](../DatBanh.md) giữ lượng khi tạo đơn COD trong transaction, phí cố định 25.000đ do BackEnd tính. [UC-03](../ThongTinCaNhan.md) chỉ đọc/sửa hồ sơ của chủ phiên và không lưu hồ sơ thật vào localStorage. Các dữ liệu nghiệp vụ còn lại là minh họa: Web lưu trong localStorage `lo-vi-song-design-v1`; Windows Forms lưu trong bộ nhớ. Phiên chỉ nằm trong bộ nhớ. Các quy tắc UI không thay thế kiểm tra quyền, transaction hoặc concurrency ở BackEnd.

Phí giao 25.000 đồng là giá trị minh họa, không phải chính sách đã chốt. Mật khẩu nhập vào các form mẫu không được lưu. Không hỗ trợ thanh toán online, điểm thưởng, voucher, chế biến nguyên liệu hoặc chọn kích thước theo yêu cầu vì ngoài phạm vi tài liệu.

## Kiểm tra

### Chỉnh sửa theo ảnh phản hồi

- Bảng khách hàng dùng cột tên đủ rộng, cột liên hệ hiển thị điện thoại và email trên hai dòng. Hàng tự tăng chiều cao, có tooltip và hộp hồ sơ xem đầy đủ. Cửa sổ hẹp được phép cuộn ngang trong bảng thay vì cắt dữ liệu. Bộ lọc trạng thái và các số tổng hợp cập nhật theo thay đổi tài khoản.
- Báo cáo tách nhóm chọn ngày, số tổng hợp và hai bảng có tiêu đề riêng. Bảng trạng thái điều chỉnh chiều cao hàng theo vùng hiển thị, thấy đủ 8 trạng thái ở cửa sổ desktop thông thường. Cột số lượng và tiền có độ rộng riêng; không chia đều mọi cột.
- Trạng thái giỏ hàng trống dùng vòng biểu tượng riêng, chữ có phân cấp, nút 46 px và mũi tên 19 px. CSS biểu tượng trang trí không tác động đến icon trong nút.
- Kiểm tra hồi quy native bằng `--layout-test`: cửa sổ 1120×740, 1360×850 và 1600×900, tên/email, lọc khách và bảng báo cáo. Web kiểm tra trạng thái rỗng ở 375, 768, 1440 px và kích hoạt nút bằng bàn phím.

```powershell
& FrontEnd/Desktop/bin/Debug/net8.0-windows/LoViSong.Desktop.exe --layout-test
```

- Kiểm tra cú pháp JavaScript và tải các route, ảnh, font.
- Kiểm tra các luồng Web: tìm bánh, giỏ hàng, đăng nhập mẫu, đặt/giữ hàng, hủy/hoàn giữ, xác nhận, chuẩn bị, phân công, thu thiếu bị từ chối, giao hoàn tất/chốt tồn, bàn giao thiếu, từ chối đơn, giao thất bại/giao lại, quyền tra cứu của nhân viên.
- Kiểm tra 14 route Web ở 375 px; màn hình chính ở 768, 812 ngang và 1440 px; reduced-motion. Bảng được phép cuộn trong vùng riêng.
- Build solution Windows Forms; kiểm tra dựng đủ các UserControl; kiểm tra lượng tồn và lý do trong dữ liệu mẫu; render màn hình native bằng DrawToBitmap và kiểm tra trực quan.

Các lệnh kiểm tra native, sau khi build:

```powershell
dotnet build QuanLyBanBanh.sln
& FrontEnd/Desktop/bin/Debug/net8.0-windows/LoViSong.Desktop.exe --self-test
```

Để render lại các màn hình Windows Forms:

```powershell
& FrontEnd/Desktop/bin/Debug/net8.0-windows/LoViSong.Desktop.exe --snapshot "Docs/GiaoDien/Previews"
```

## Nguồn ảnh và font

Ảnh chỉ dùng minh họa; không lấy từ website mẫu. Ảnh Unsplash đã tải vào Assets/images:

| Tệp ảnh | Nguồn |
|---|---|
| strawberry.jpg | https://images.unsplash.com/photo-1535141192574-5d4897c12636 |
| berry.jpg | https://images.unsplash.com/photo-1464305795204-6f5bbfc7fb81 |
| celebration.jpg | https://images.unsplash.com/photo-1578985545062-69928b1d9587 |
| cupcake.jpg | https://images.unsplash.com/photo-1486427944299-d1955d23e34d |
| chocolate.jpg | https://images.unsplash.com/photo-1606313564200-e75d5e30476c |
| croissant.jpg | https://images.unsplash.com/photo-1555507036-ab1f4038808a |
| dessert.jpg | https://images.unsplash.com/photo-1488477181946-6428a0291777 |
| bakery.jpg | https://images.unsplash.com/photo-1509440159596-0249088772ff |

Google Fonts: DM Sans và Playfair Display; giấy phép OFL kèm thư mục Assets/fonts. Màu hồng và logo vector riêng do bản thiết kế tạo; tên thương hiệu do người dùng chỉ định.

UC-05 tìm/lọc tại BackEnd đã nối trên menu hiện có. Danh mục truyền bằng mã thật; có kết hợp từ khóa, kết quả trống và thử lại. Xem [TimKiemBanh.md](../TimKiemBanh.md).
