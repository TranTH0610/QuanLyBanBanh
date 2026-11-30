# UC-05 — Tìm kiếm và lọc bánh

Hoàn thành ngày 2026-11-30 theo UC-05.1 và UC-05.2 trong tài liệu nhóm. Không yêu cầu đăng nhập. Dùng database thật, không thay schema 17 bảng/104 cột, không thêm bánh thường trực.

## Thư mục và luồng gọi

| Thành phần | File và phương thức |
|---|---|
| Form tên, danh mục và kết quả | [GiaoDienTimKiemBanh.js](../FrontEnd/Web/KhachHang/UC05_TimKiemBanh/GiaoDienTimKiemBanh.js) — `hienThiDanhSachBanh` |
| Gọi API tìm/lọc | [KhachTimKiemBanh.js](../FrontEnd/Web/ApiClients/KhachHang/UC05_TimKiemBanh/KhachTimKiemBanh.js) — `layKetQuaTimKiem` |
| Bộ tải và hủy yêu cầu dùng chung với UC-04 | [XuLyXemBanh.js](../FrontEnd/Web/KhachHang/UC04_XemBanh/XuLyXemBanh.js) — `taiDuLieuXemBanh` |
| API | [DieuKhienTimKiemBanh.cs](../BackEnd/API/Controllers/KhachHang/UC05_TimKiemBanh/DieuKhienTimKiemBanh.cs) — `TimKiem` |
| DTO đầu vào | [YeuCauTimKiemBanh.cs](../BackEnd/Contracts/Requests/KhachHang/UC05_TimKiemBanh/YeuCauTimKiemBanh.cs) |
| BLL riêng UC-05 | [DichVuTimKiemBanh.cs](../BackEnd/BLL/KhachHang/UC05_TimKiemBanh/DichVuTimKiemBanh.cs) — `TimKiem` |
| Domain dùng chung, đặt một bản ở UC-04 | [Banh.cs](../BackEnd/Domain/KhachHang/UC04_XemBanh/Banh.cs) — `TimTheoTen`, `LocTheoDanhMuc` |
| DAL dùng chung | [KhoBanh.cs](../BackEnd/DAL/Repositories/KhoBanh.cs) — `TimKiem` |
| Ghép phản hồi dùng chung với UC-04 | [DichVuXemBanh.cs](../BackEnd/BLL/KhachHang/UC04_XemBanh/DichVuXemBanh.cs) — `TaoDanhSach` |

Luồng: form menu → khách HTTP → controller → dịch vụ UC-05 → lớp `Banh` → `KhoBanh` → SQL Server. Kết quả được dịch vụ xem bánh ghép danh mục và tồn, rồi hiển thị bằng thẻ bánh dùng chung UC-04. Mã bánh trong kết quả được dùng nguyên khi xem chi tiết UC-04.2 hoặc thêm giỏ UC-07.2.

## Domain và trách nhiệm

Giữ bảy thuộc tính cùng file `Banh.cs`, bổ sung hai chữ ký công khai đúng mục 4.3.7:

```csharp
public List<Banh> TimTheoTen(string tuKhoa)
public List<Banh> LocTheoDanhMuc(int maDanhMuc)
```

`Banh` chuẩn hóa khoảng trắng, kiểm tra giới hạn từ khóa và mã danh mục. Từ khóa trống dùng lại `LayDangBan()`. BLL gọi trực tiếp `TimTheoTen` và `LocTheoDanhMuc` theo sequence. Tìm tên xong mới tra `DanhMucBanh.TimTheoMa`; lọc danh mục phải kiểm tra danh mục trước. Khi kết hợp, dùng hai truy vấn rồi giao kết quả theo mã bánh. Không thêm phương thức nghiệp vụ công khai ngoài sơ đồ. Thuộc tính và hành vi không tách file, không sao chép Banh sang UC-05.

BLL chỉ phối hợp truy vấn và phản hồi. DAL sử dụng tham số `NVARCHAR`/`INT`; `CHARINDEX` tìm chuỗi nguyên văn nên `%`, `_`, `[` không mở rộng thành wildcard. So khớp Unicode không phân biệt hoa/thường bằng `Latin1_General_100_CI_AS`, có phân biệt dấu. Chưa bổ sung tìm không dấu, gần đúng hoặc phân trang ngoài yêu cầu.

## API và quy tắc

`GET /api/banh/tim-kiem?tuKhoa=...&maDanhMuc=...`

- `tuKhoa` tùy chọn, tối đa 150 ký tự; bỏ trống hoặc chỉ khoảng trắng trả danh sách mặc định.
- `maDanhMuc` tùy chọn; nếu có phải là INT dương. Bỏ tham số để bỏ lọc danh mục.
- Hai điều kiện kết hợp bằng AND. Không tìm thấy, danh mục không tồn tại/ngừng hoạt động hoặc chưa có bánh đều trả 200 với `cacBanh: []`.
- Chỉ trả bánh `DANG_BAN` hoặc `HET_HANG` trong danh mục `ACTIVE`, giống UC-04. Bánh hết hàng vẫn xem được nhưng không thêm giỏ.
- Phản hồi dùng DTO UC-04: `cacBanh`, `cacDanhMuc`. Luôn trả toàn bộ danh mục hoạt động, kể cả danh mục chưa có bánh, để khách đổi/bỏ lọc.
- Giá, tên, ảnh, khả dụng lấy từ database; không giữ/trừ tồn hoặc sửa dữ liệu khi tìm.
- Đầu vào sai trả 400; lỗi SQL trả 503 với thông báo chung. Phản hồi thành công có `Cache-Control: no-store`.
- `/api/banh` và `/api/banh/{maBanh}` tiếp tục hoạt động như UC-04; đường dẫn cố định `tim-kiem` được định tuyến riêng với mã bánh.

## Cách thử trên Web

Chạy API và Web theo README. Mở `http://127.0.0.1:4173/Web/#menu`:

1. Nhập một phần tên rồi bấm **Tìm bánh**.
2. Chọn một danh mục để kết hợp với tên đang tìm.
3. Xóa từ khóa rồi tìm để chỉ lọc danh mục; chọn **Tất cả bánh** để bỏ lọc danh mục.
4. Chọn tên bánh để xem chi tiết hoặc nút thêm giỏ khi còn khả dụng.

URL Web dùng `q` là tên cần tìm và `category` là **mã danh mục**, ví dụ `#menu?q=bánh&category=12`. Link danh mục trang chủ cũng dùng mã. Nhãn tên chỉ để hiển thị, không làm định danh. `sort=asc/desc` giữ cách sắp xếp giá có sẵn tại trình duyệt, không lọc lại danh sách tên/danh mục ở FrontEnd.

Có trạng thái tải, trống, lỗi/thử lại và bộ lọc không hợp lệ. Bộ lọc nằm trên URL nên được phục hồi khi thử lại, đổi danh mục hoặc dùng Back/Forward. Rời trang hủy lượt tải cũ. Tên/từ khóa được escape, ảnh dùng lại xử lý ảnh UC-04.

Database hiện chưa có bánh thường trực sau khi dọn dữ liệu thử, nên menu thật có thể trống. Không tự thay bằng bánh mẫu.

## Kiểm tra đúng phạm vi

```powershell
dotnet build BackEnd/KiemThu/UC05_TimKiemBanh/LoViSong.KiemThuTimKiemBanh.csproj --output BackEnd/KiemThu/UC05_TimKiemBanh/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC05_TimKiemBanh/obj/ChayKiemThu/LoViSong.KiemThuTimKiemBanh.dll
# Chỉ Web; cần Node, Playwright và Edge được cấu hình như UC-04:
dotnet BackEnd/KiemThu/UC05_TimKiemBanh/obj/ChayKiemThu/LoViSong.KiemThuTimKiemBanh.dll --web
```

Đạt **21 yêu cầu API, 2 điều kiện đầu vào Domain và 14 trường hợp Web**. Build 0 lỗi/0 cảnh báo. Kiểm tra gồm mặc định, khoảng trắng, Unicode/hoa thường, kết hợp bộ lọc, danh mục trống, mã sai, ký tự đặc biệt/SQL, hết hàng, đọc trạng thái mới, thử lại sau lỗi, hủy phản hồi cũ, thoát sang chi tiết/giỏ và bố cục 375/768/1440 px. Chỉ kiểm tra thêm danh sách/chi tiết UC-04 do dùng chung mã; không chạy lại toàn bộ bộ kiểm tra.

Mỗi lần dùng API cổng riêng và bánh/danh mục có tiền tố ngẫu nhiên; dọn đúng dữ liệu thử sau khi chạy. Xác nhận tồn và thời điểm cập nhật tồn không đổi, không reset hoặc xóa dữ liệu người dùng.

Sau sửa sequence ngày 2026-11-30: đạt 21 yêu cầu API, 2 điều kiện Domain và 4 kiểm tra thứ tự truy vấn. Xem [DoiChieuSoDoTuanTu.md](DoiChieuSoDoTuanTu.md) về lời gọi và quyết định xử lý danh sách/từ khóa trống.
