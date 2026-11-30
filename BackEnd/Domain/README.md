# Các lớp nghiệp vụ

Mỗi lớp được viết trong một file C# tương ứng, chứa thuộc tính và phương thức theo thiết kế đã thống nhất:

## Thư mục theo tác nhân và UC

```text
Domain/
├── DungChung/
│   ├── UC01_DangNhap/
│   │   ├── TaiKhoan.cs
│   │   ├── IKhoTaiKhoan.cs
│   │   └── IKiemTraMatKhau.cs
│   ├── UC10_DoiSoatCOD/
│   │   ├── DoiSoatCOD.cs
│   │   └── IKhoDoiSoatCOD.cs
│   └── IGiaoDichDuLieu.cs
├── KhachHang/
│   ├── UC02_DangKy/
│   │   ├── KhachHang.cs
│   │   └── IKhoKhachHang.cs
│   ├── UC03_ThongTinCaNhan/
│   │   ├── DiaChiGiao.cs
│   │   └── IKhoDiaChiGiao.cs
│   ├── UC04_XemBanh/
│   │   ├── Banh.cs
│   │   ├── DanhMucBanh.cs
│   │   ├── TonBanh.cs
│   │   ├── IKhoBanh.cs
│   │   ├── IKhoDanhMucBanh.cs
│   │   └── IKhoTonBanh.cs
│   ├── UC06_DatBanh/
│   │   ├── DonHang.cs
│   │   ├── ChiTietDon.cs
│   │   ├── IKhoDonHang.cs
│   │   └── IKhoChiTietDon.cs
│   ├── UC07_GioHang/
│   │   ├── GioHang.cs
│   │   ├── MucGioHang.cs
│   │   ├── IKhoGioHang.cs
│   │   └── IKhoMucGioHang.cs
│   └── UC08_TheoDoiVaHuyDon/
│       ├── LichSuDon.cs
│       └── IKhoLichSuDon.cs
├── Admin/
│   └── UC10_DoiSoatCOD/
│       ├── NhatKyQuanTri.cs
│       └── IKhoNhatKyQuanTri.cs
└── NguoiGiaoHang/
    └── UC09_KetQuaGiaoHang/
        ├── LanGiao.cs
        ├── PhieuThuCOD.cs
        ├── IKhoLanGiao.cs
        └── IKhoPhieuThuCOD.cs
```

Thư mục tuân theo nhóm tác nhân → UC. `TaiKhoan` đặt ở nhóm dùng chung UC-01 và được UC-02 gọi lại, gồm cả hành vi tạo tài khoản. Không tạo bản `TaiKhoan` thứ hai dưới UC-02. Mỗi lớp giữ thuộc tính và phương thức trong cùng file. Các file `I...` là hợp đồng kỹ thuật, không phải file chứa phương thức bị tách khỏi lớp. Namespace lớp giữ ổn định là `LoViSong.Domain` để các UC cùng tham chiếu một kiểu dữ liệu.

## Danh sách lớp theo tài liệu

UC-08 dùng lại DonHang/ChiTietDon tại UC-06 và TonBanh tại UC-04, bổ sung đúng các phương thức TimTheoMaVaKhach, LayTheoKhach, HuyDon, LayTheoDon và HoanSoLuong trong file lớp đang có. LichSuDon đặt tại UC-08 có bảy thuộc tính và hai phương thức LayTheoDon/GhiChuyenTrangThai; constructor nhận kho là phụ thuộc kỹ thuật. Các UC-09/UC-13/UC-14 dùng lại các lớp này khi triển khai, không tạo bản sao. Xem [đối chiếu và tích hợp UC-08](../../Docs/UseCaseMapping.md#chuẩn-bị-tích-hợp-uc-08-với-các-uc-liên-quan).

1. TaiKhoan.cs
2. KhachHang.cs
3. NhanVien.cs
4. DiaChiGiao.cs
5. NhatKyQuanTri.cs
6. DanhMucBanh.cs
7. Banh.cs
8. TonBanh.cs
9. NhatKyTon.cs
10. GioHang.cs
11. MucGioHang.cs
12. DonHang.cs
13. ChiTietDon.cs
14. LichSuDon.cs
15. LanGiao.cs
16. PhieuThuCOD.cs
17. DoiSoatCOD.cs

UC-01 đã triển khai `TaiKhoan.cs` với đủ sáu thuộc tính và bốn phương thức đúng tên, tham số và kiểu trả về của tài liệu: `TimTheoTen(string): TaiKhoan?`, `KiemTraMatKhau(string): bool`, `KiemTraHoatDong(): bool`, `LayVaiTro(): string`. Thuộc tính và phương thức nằm cùng file lớp. Constructor nhận kho tài khoản và bộ kiểm tra băm làm phụ thuộc kỹ thuật; không thêm tham số vào bốn phương thức nghiệp vụ. `TimTheoTen` gọi DAL qua `IKhoTaiKhoan`, còn `KiemTraMatKhau` gọi bộ kiểm tra qua `IKiemTraMatKhau`. Xem [đối chiếu triển khai UC-01](../../Docs/DangNhap.md).

UC-02 bổ sung `KiemTraTrungTen(string): bool` và `TaoTaiKhoan(string, string, string): TaiKhoan` ngay trong `DungChung/UC01_DangNhap/TaiKhoan.cs`. Lớp `KhachHang/UC02_DangKy/KhachHang.cs` có đủ sáu thuộc tính và hai phương thức `KiemTraTrungLienHe(string?, string): bool`, `TaoHoSo(int, string, string, string?): KhachHang`. Email dùng nullable theo schema đã chốt. Xem [triển khai UC-02](../../Docs/DangKy.md).

UC-03 dùng lại `KhachHang.cs` ở UC-02 và bổ sung `TimTheoTaiKhoan(int)`, `CapNhatLienHe(string, string, string?)` trong cùng file. `DiaChiGiao.cs` giữ sáu thuộc tính và ba phương thức gốc mục 4.3.4. Người dùng đã cho phép thêm `TaoDiaChi(int, string, string, string)` để khách mới có thể lưu địa chỉ. Chi tiết quyết định và vị trí file nằm trong [ThongTinCaNhan.md](../../Docs/ThongTinCaNhan.md).

Các lớp và phương thức thuộc UC chưa triển khai không có phương thức rỗng hoặc báo giả là đã có nghiệp vụ.

UC-04 có lớp `Banh` với bảy thuộc tính và `LayDangBan()`, `TimTheoMa(int)`; `DanhMucBanh` có bốn thuộc tính và `TimTheoMa(int)`; `TonBanh` có bốn thuộc tính và `TinhSoKhaDung()`. Các lớp dùng lại cho những UC sau, không tạo bản sao. Xem [XemBanh.md](../../Docs/XemBanh.md) về ánh xạ, trạng thái công khai và phạm vi chỉ đọc.

UC-05 bổ sung `TimTheoTen(string): List<Banh>` và `LocTheoDanhMuc(int): List<Banh>` ngay trong `KhachHang/UC04_XemBanh/Banh.cs` theo mục 4.3.7. Không tạo bản sao Banh ở UC-05. Domain chuẩn hóa/kiểm tra đầu vào; BLL gọi trực tiếp hai phương thức theo sequence, kết hợp bằng giao kết quả; DAL thực thi truy vấn có tham số. Xem [TimKiemBanh.md](../../Docs/TimKiemBanh.md) để tra từng tầng và cách kiểm tra.

UC-06 có `DonHang` (11 thuộc tính, `KiemTraThongTinGiao`, `TaoDon`, `TinhTongCOD`) và `ChiTietDon` (6 thuộc tính, `TaoChiTiet`, `TinhThanhTien`) theo sơ đồ. UC-06.1 bổ sung `GiuSoLuong(int): bool` ngay trong `TonBanh.cs` của UC-04. Dùng lại khách, giỏ, bánh; không sao chép theo UC. `DonHang.NhanChiTiet` là helper nội bộ thể hiện quan hệ đơn–chi tiết, không thêm thuộc tính schema. Xem [DatBanh.md](../../Docs/DatBanh.md).

UC-07 có `GioHang` và `MucGioHang`, giữ thuộc tính và phương thức gốc trong cùng file. Dùng lại `KhachHang` và `Banh` của các UC trước; tạo giỏ ở lần thêm đầu trong giao dịch của `ThemBanh`, không thêm phương thức công khai ngoài sơ đồ. Xem [GioHang.md](../../Docs/GioHang.md).

Ngày 2026-11-30: đã đưa việc tìm/cộng mục và tính tổng về `GioHang`/`MucGioHang`. `MucGioHang` tự kiểm tra số lượng, giá và khả dụng trước khi ghi, dùng chung kiểm tra cho thêm/sửa. BLL phối hợp danh tính/giao dịch, DAL lưu số lượng cuối và bảo vệ điều kiện ghi đồng thời. Các phương thức hỗ trợ nội bộ vẫn nằm cùng file lớp; danh sách mục là quan hệ nội bộ, không thêm thuộc tính công khai hay cột database. Bảng tra từng phương thức và liên kết file ở mục “Phân chia hành vi hướng đối tượng” trong GioHang.md.

Đối chiếu sequence ngày 2026-11-30: BLL trực tiếp gọi lấy mục giỏ và kiểm tra khả dụng trước thao tác ghi; MucGioHang gọi GioHang tính tổng sau cập nhật UC-07.3. Các helper nội bộ gắn quan hệ đã có trong sơ đồ, không thêm thuộc tính công khai. Xem [DoiChieuSoDoTuanTu.md](../../Docs/DoiChieuSoDoTuanTu.md).

UC-09 đã triển khai LanGiao (8 thuộc tính) và PhieuThuCOD (5 thuộc tính) trong NguoiGiaoHang/UC09_KetQuaGiaoHang. Dùng lại DonHang, ChiTietDon, TonBanh và LichSuDon; bổ sung TimTheoMaId/HoanThanh/GhiNhanGiaoThatBai trong DonHang.cs, ChotSoLuongBan trong TonBanh.cs đúng sơ đồ. Các kho và constructor là phụ thuộc kỹ thuật đã được người dùng duyệt. Xem Docs/UseCaseMapping.md, mục UC-09, để tra chữ ký, sequence và điểm tích hợp UC-13/UC-10/UC-12.

UC-10: DoiSoatCOD (7 thuộc tính, 4 phương thức gốc) ở DungChung/UC10_DoiSoatCOD; NhatKyQuanTri (7 thuộc tính, GhiNhatKy) ở Admin/UC10_DoiSoatCOD. PhieuThuCOD bổ sung LayTheoKhoangNgay/TimTheoMa ngay tại file UC-09. Mỗi lớp giữ thuộc tính/phương thức chung file; interface kho là phụ thuộc kỹ thuật. Xem [DoiSoatCOD.md](../../Docs/DoiSoatCOD.md).
