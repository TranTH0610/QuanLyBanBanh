# UC-04 — Xem danh sách và chi tiết bánh

Bước 6, ngày 2026-11-29. Đã triển khai UC-04.1 xem danh sách và UC-04.2 xem chi tiết, cả hai không cần đăng nhập. Đọc từ SQL Server thật, không dùng `state.products` hoặc localStorage để quyết định bánh đang kinh doanh. Không thay schema 17 bảng/104 cột và không thêm bánh mẫu thường trực.

## Thư mục theo tác nhân và UC

| Thành phần | Vị trí |
|---|---|
| Lớp và hợp đồng kho dùng chung | `BackEnd/Domain/KhachHang/UC04_XemBanh` |
| Kho dữ liệu | `BackEnd/DAL/Repositories/KhoBanh.cs`, `KhoDanhMucBanh.cs`, `KhoTonBanh.cs` |
| Điều phối | `BackEnd/BLL/KhachHang/UC04_XemBanh/DichVuXemBanh.cs` |
| Controller | `BackEnd/API/Controllers/KhachHang/UC04_XemBanh/DieuKhienXemBanh.cs` |
| DTO phản hồi | `BackEnd/Contracts/Responses/KhachHang/UC04_XemBanh` |
| Khách HTTP | `FrontEnd/Web/ApiClients/KhachHang/UC04_XemBanh/KhachXemBanh.js` |
| Giao diện, tải dữ liệu, CSS | `FrontEnd/Web/KhachHang/UC04_XemBanh` |
| Kiểm tra API và dữ liệu tạm | `BackEnd/KiemThu/UC04_XemBanh` |
| Kiểm tra Web | `FrontEnd/Web/KiemThu/UC04_XemBanh/KiemTraXemBanh.cjs` |

Các lớp Domain có thuộc tính và phương thức cùng file, thuộc tính `get; set;`, tên biến rõ nghĩa, không dùng biến đệm có tiền tố `_` hoặc cú pháp `=>` trong Domain. Lớp được viết một lần và sẽ được các UC tiếp theo gọi lại, không sao chép theo tác nhân.

Đối chiếu sơ đồ lớp mục 4.3.6–4.3.8:

- `Banh.cs`: bảy thuộc tính `MaBanh`, `MaDanhMuc`, `TenBanh`, `DonGiaHienHanh`, `MoTa`, `DuongDanHinhAnh`, `TrangThaiBan`; hai phương thức `LayDangBan(): List<Banh>` và `TimTheoMa(int): Banh?`.
- `DanhMucBanh.cs`: bốn thuộc tính theo tài liệu; `TimTheoMa(int): DanhMucBanh?` được dùng lại để đọc tên/trạng thái danh mục cho chi tiết.
- `TonBanh.cs`: bốn thuộc tính theo tài liệu; `TinhSoKhaDung(): int` tính hiện có trừ đang giữ. Không thêm thuộc tính số khả dụng vào Domain hoặc cột mới vào DB.
- Các cột mô tả và ảnh nullable theo schema đã chốt. DTO ghép thêm tên danh mục, số khả dụng và cờ `CoTheDat` để hiển thị; đó là thông tin tính ra, không phải thuộc tính nghiệp vụ mới của các lớp gốc.

Những phương thức tìm/lọc API, tạo/sửa bánh, giữ/hoàn/chốt hoặc điều chỉnh tồn thuộc các UC khác chưa triển khai trong bước này. Không tạo phương thức rỗng để giả lập hoàn thành toàn bộ lớp.

## API và quy tắc hiển thị

| Phương thức | Đường dẫn | Phản hồi |
|---|---|---|
| GET | `/api/banh` | `cacBanh`, `cacDanhMuc` hoạt động |
| GET | `/api/banh/{maBanh}` | Thông tin công khai của bánh được chọn |

API công khai, chỉ đọc. Danh sách có thứ tự mã tăng dần. Mã không phải số/nguyên dương trả 400; bánh không tồn tại, tạm ngừng hoặc thuộc danh mục ngừng trả 404; lỗi SQL trả 503 với thông báo chung. Các phản hồi thành công có `Cache-Control: no-store` để trình duyệt không tái sử dụng tình trạng tồn cũ.

- Danh sách gồm `DANG_BAN` và `HET_HANG` trong danh mục `ACTIVE`; không công khai `TAM_NGUNG` hoặc danh mục `INACTIVE`.
- Số khả dụng lấy từ `TonBanh.TinhSoKhaDung()`. Chỉ `DANG_BAN` và số khả dụng > 0 mới có `CoTheDat = true`.
- `HET_HANG` vẫn xem được, `CoTheDat = false` kể cả khi dòng tồn còn dương. API vẫn trả số khả dụng tính đúng theo tồn; UI ưu tiên nhãn hết hàng và không gợi ý có thể đặt.
- Thiếu dòng TON_BANH thì khả dụng bằng 0 và không thể đặt, không suy diễn còn hàng hoặc tự tạo dòng tồn.
- Không trả số hiện có/đang giữ nội bộ. Không giữ, hoàn, chốt hoặc thay đổi thời điểm tồn khi khách xem bánh.
- Danh sách đọc bánh, danh mục và tồn theo lô để tránh một truy vấn tồn riêng cho mỗi bánh. Mã bánh được truyền qua tham số JSON của SQL Server 2022, không ghép giá trị vào chuỗi SQL.

## Giao diện và phạm vi

Trang chủ `#home`, menu `#menu` và chi tiết `#product/{maBanh}` lấy bánh thật. Hình thương hiệu trên banner vẫn là ảnh minh họa có sẵn; ảnh sản phẩm dùng đúng `hinh_anh_url` từ DB. Khi chưa có ảnh, đường dẫn ảnh sai hoặc tải ảnh lỗi, UI hiện “Ảnh đang cập nhật” thay vì lấy ảnh bánh khác. Tên/mô tả được escape trước khi đưa vào HTML; chỉ chấp nhận URL ảnh HTTP(S).

Có trạng thái tải, lỗi/thử lại, danh sách trống và bánh không khả dụng. Rời trang hủy chờ, bỏ phản hồi cũ. Bánh hết hàng vẫn có chi tiết nhưng không có thao tác đặt mua hoạt động. Thẻ bánh dùng một hàm hiển thị chung cho trang chủ, menu và phần gợi ý. Phần gợi ý tải lỗi không làm mất chi tiết chính đã tải thành công.

Người dùng đã đồng ý nối thêm giỏ với bánh thật. Thẻ bánh và chi tiết có nút thêm khi còn khả dụng; khách đăng nhập thao tác giỏ riêng lưu tại database, không đưa mã bánh thật vào giỏ mẫu. Xem [GioHang.md](GioHang.md). Giỏ đã nối [UC-06 đặt bánh](DatBanh.md) thật; các màn hình danh sách đơn thuộc UC sau còn là mẫu.

Ngày 2026-11-30: bộ lọc tên/danh mục đã được chuyển sang API của [UC-05](TimKiemBanh.md), dùng lại Domain và cách ghép phản hồi UC-04. Sắp xếp giá có sẵn vẫn thực hiện trên trình duyệt; không bổ sung phân trang mới ngoài sơ đồ lớp.

Ngày 2026-11-30 đã nhập 8 bánh và 5 danh mục từ bản gộp mẫu theo yêu cầu người dùng; xem DatabaseSchema.md. Menu đọc dữ liệu này qua API, không quay về dữ liệu trong trình duyệt khi API rỗng hoặc lỗi.

## Chạy và kiểm tra đúng phạm vi

Chạy API và Web như [hướng dẫn hệ thống](../README.md). Khi API đang mở phiên cũ, cần khởi động lại sau khi build. Mở `http://127.0.0.1:4173/Web/#menu` hoặc chọn Menu bánh trên thanh điều hướng; không cần đăng nhập.

Kiểm tra API bằng cổng riêng và dữ liệu tạm, không dừng API người dùng đang mở:

```powershell
dotnet build BackEnd/KiemThu/UC04_XemBanh/LoViSong.KiemThuXemBanh.csproj --output BackEnd/KiemThu/UC04_XemBanh/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC04_XemBanh/obj/ChayKiemThu/LoViSong.KiemThuXemBanh.dll
```

Chỉ kiểm tra Web (cần Node, Playwright, Edge và cấu hình thư viện như các UC trước):

```powershell
dotnet BackEnd/KiemThu/UC04_XemBanh/obj/ChayKiemThu/LoViSong.KiemThuXemBanh.dll --web
```

Kết quả ngày 2026-11-29: build 0 lỗi/0 cảnh báo; **18 trường hợp API và 17 trường hợp Web (375/768/1440 px) đạt**. Kiểm tra gồm danh sách rỗng thật trước tạo dữ liệu thử, các trạng thái bánh/danh mục, số khả dụng, giá decimal, cột nullable, ảnh lỗi/sai giao thức, tên và mô tả chứa HTML, mã sai, đọc trạng thái mới, thử lại sau lỗi tải và hủy phản hồi khi đổi trang. Số lượng và thời điểm tồn không thay đổi. Bánh, danh mục và tồn tạm được dọn sau mỗi lần chạy; không reset dữ liệu người dùng, không chạy lại các UC khác hoặc Windows Forms.
