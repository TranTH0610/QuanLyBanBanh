# UC-10 — Đối soát tiền COD

Hoàn thành 2026-11-30; đối chiếu đặc tả UC-10.1–10.3, sơ đồ lớp và hình sequence 3.37–3.39 trong `C6_Nhom07_Da_chinh_sua.docx`.

## UC liên quan và quyền

- UC-01: dùng phiên chung, kiểm tra lại trạng thái tài khoản/hồ sơ tại BackEnd.
- UC-09: dùng phiếu thu thật của đơn hoàn thành/lần giao thành công, tiền thu khớp COD.
- UC-12 sau này đọc tiền thu trong `PHIEU_THU_COD`; bàn giao/đối soát không tạo thêm doanh thu. Chưa viết nghiệp vụ báo cáo.
- UC-13 xử lý đơn độc lập; UC-10 không đổi trạng thái đơn, tồn hoặc lần giao. Không viết trước UC-13.

Nhân viên dùng `FrontEnd/Web/NhanVien/TrangNhanVien.html#staff/cod`: tra cứu ngày/mã đơn/người giao/tình trạng, xem chi tiết, nhập số thực nhận, xác nhận đã kiểm đếm tiền mặt. Admin dùng Windows Forms → **Đối soát COD** → **Kiểm tra**: xem thông tin tiền và lịch sử, lưu kết quả/hướng xử lý. Chưa bàn giao chỉ được xem. Khách/người giao không có quyền UC-10; nhân viên không kiểm tra quản trị; Admin không gọi API nhận tiền của nhân viên.

## Vị trí mã

| Tầng | Đường dẫn | Trách nhiệm |
|---|---|---|
| Domain chung | `BackEnd/Domain/DungChung/UC10_DoiSoatCOD/DoiSoatCOD.cs` | 7 thuộc tính, 4 phương thức gốc cùng file |
| Domain Admin | `BackEnd/Domain/Admin/UC10_DoiSoatCOD/NhatKyQuanTri.cs` | 7 thuộc tính, `GhiNhatKy` cùng file |
| Domain dùng lại | `BackEnd/Domain/NguoiGiaoHang/UC09_KetQuaGiaoHang/PhieuThuCOD.cs` | Thêm đúng `LayTheoKhoangNgay`, `TimTheoMa` từ sơ đồ; không sao chép lớp |
| DAL | `BackEnd/DAL/Repositories/` | `KhoDoiSoatCOD`, `KhoNhatKyQuanTri`, `KhoPhieuThuCOD`; SQL có tham số và transaction |
| BLL chung | `BackEnd/BLL/DungChung/UC10_DoiSoatCOD/` | `DichVuTraCuuCOD`: đọc danh sách/chi tiết và danh tính |
| BLL nhân viên | `BackEnd/BLL/NhanVien/UC10_2_BanGiaoCOD/` | `DichVuBanGiaoCOD`: ghi thực nhận một lần |
| BLL Admin | `BackEnd/BLL/Admin/UC10_DoiSoatCOD/` | `DichVuKiemTraCOD`: cập nhật/nhật ký cùng giao dịch |
| Web | `FrontEnd/Web/NhanVien/UC10_DoiSoatCOD/` | `GiaoDienDoiSoatCOD.js`, `XuLyDoiSoatCOD.js`; không dùng localStorage cho COD |
| Client Web | `FrontEnd/Web/ApiClients/DungChung/UC10_1_TraCuuCOD/`, `NhanVien/UC10_2_BanGiaoCOD/` | Đọc dùng chung và ghi theo tác nhân |
| WinForms | `FrontEnd/Desktop/Admin/UC10_DoiSoatCOD/` | `UcDoiSoat.cs`, `FrmKiemTraCOD.cs` |
| Client WinForms | `FrontEnd/Desktop/ApiClients/Admin/UC10_DoiSoatCOD/KhachDoiSoatCOD.cs` | Nhận phiên từ `FrmDangNhap` qua `FrmQuanLy`, gọi HTTP |

Interface kho, constructor, BLL/API/DTO, khóa và kiểm tra phiên bản là phần kỹ thuật theo phương án đã trình bày trước yêu cầu hoàn thành. Không thêm nghiệp vụ ngoài sơ đồ hoặc thay schema.

## Sequence → lớp/phương thức

| Hình | Thứ tự bên gọi BLL → Domain | Nhánh |
|---|---|---|
| 3.37 / 10.1 | `DichVuTraCuuCOD.TraCuu` → `PhieuThuCOD.LayTheoKhoangNgay` → `DoiSoatCOD.TimTheoPhieu` từng phiếu | Ngày sai 400; không khớp trả danh sách trống theo quyết định đã chốt |
| 3.38 / 10.2 | `DichVuBanGiaoCOD.GhiNhan` → `PhieuThuCOD.TimTheoMa` → `DoiSoatCOD.TimTheoPhieu` → `GhiNhanBanGiao` → `TinhChenhLech` | Không hợp lệ không ghi; đã nhận 409; tiền sai/chưa kiểm đếm 400; thiếu/thừa vẫn ghi 204 |
| 3.39 / 10.3 | `DichVuKiemTraCOD.KiemTra` → `PhieuThuCOD.TimTheoMa` → `DoiSoatCOD.TimTheoPhieu` → `TinhChenhLech` → `CapNhatKetQua` → `NhatKyQuanTri.GhiNhatKy` | Chưa bàn giao/phiên bản cũ 409; kết quả sai/thiếu ghi chú 400; lưu và nhật ký cùng commit/rollback |

`TinhChenhLech` = bàn giao − đã thu. Entity dùng phép tính này để xác định đủ/thiếu/thừa trước INSERT; BLL tiếp tục gọi theo sequence sau ghi nhận. Phép tính thuần được đối chiếu mã BLL và kiểm tra qua số tiền/kết quả trả về.

## API và quy tắc dữ liệu

| Phương thức | Đường dẫn | Quyền / nội dung |
|---|---|---|
| GET | `/api/doi-soat-cod?TuNgay=...&DenNgay=...&TuKhoa=...&TrangThai=...` | NHAN_VIEN, ADMIN |
| GET | `/api/doi-soat-cod/{maPhieuThu}` | NHAN_VIEN, ADMIN; chỉ Admin nhận lịch sử quản trị |
| POST | `/api/nhan-vien/ban-giao-cod/{maPhieuThu}` | NHAN_VIEN; `{ soTienBanGiao, daNhanTien }` |
| PUT | `/api/admin/doi-soat-cod/{maPhieuThu}` | ADMIN; `{ ketQua, huongXuLy, thoiDiemDaDoc }` |

Lọc `all`, `pending`, `difference`, `received`; `difference` gồm lệch tiền hoặc đang xử lý. Ngày UI là ngày địa phương, gửi UTC. Kết quả là `DU_TIEN`, `THIEU_TIEN`, `THUA_TIEN`, `DANG_XU_LY`; Admin chỉ chọn kết quả thực tế hoặc đang xử lý. Lệch tiền/đang xử lý bắt buộc hướng xử lý tối đa 255 ký tự. Tiền thực nhận không âm, tối đa hai chữ số lẻ. Không nhận danh tính từ client.

Giữ 17 bảng/104 cột. Khóa đơn → phiếu → đối soát và UNIQUE phiếu để chống ghi hai lần. Admin gửi đúng `ThoiDiemDaDoc`, hai phiên cùng đọc chỉ một phiên lưu được. Không thay tiền đã thu, tiền bàn giao, trạng thái đơn hoặc tồn khi kiểm tra.

`DOI_SOAT_COD` chỉ có một người/thời điểm: lần nhận đầu lưu nhân viên/ngày nhận; Admin cập nhật người/thời điểm kiểm tra. Nhật ký `KIEM_TRA_COD` / `DOI_SOAT_COD` ghi JSON trước/sau, người nhận/thời điểm gốc và người kiểm tra trong cùng transaction. Tra cứu lấy thông tin nhận ban đầu từ nhật ký đầu tiên. Không ghi mật khẩu/token.

Đã chạy `Database/Scripts/05_BoSungHoSoAdmin.sql`: bổ sung hồ sơ còn thiếu cho `CauChanToDi` (Quản lý cửa hàng, ADMIN, ACTIVE, số điện thoại mẫu 0905678901); giữ nguyên tài khoản/mật khẩu. Script không ghi đè hồ sơ đã có.

## Kiểm tra riêng UC-10

- 43 yêu cầu HTTP: quyền/đầu vào, đủ/thiếu/thừa và tiền lẻ, bàn giao trùng/đồng thời, Admin đồng thời/phiên bản cũ, lịch sử, lọc và giữ nguyên đơn/phiếu/tồn.
- Kho theo dõi SQL thật kiểm tra thứ tự 3.37–3.39; lỗi sau INSERT nhật ký chứng minh rollback cả nhật ký/đối soát.
- 9 trường hợp Web: tải thật, 375/768/1440, xác nhận/đóng form, chống gửi lặp, chi tiết tiền lẻ, rỗng/lọc, lỗi kết nối/thử lại và đăng xuất.
- 8 trường hợp WinForms: chưa nhận, bảng thật, ghi chú, tiền chỉ đọc, lưu, nhật ký/tiền gốc, phiên bản cũ và lịch sử.
- Fixture riêng được dọn sau chạy, không thay dữ liệu mẫu. API kiểm tra cổng riêng tự đóng; không chạy toàn bộ UC khác.

```powershell
dotnet build BackEnd/KiemThu/UC10_DoiSoatCOD/LoViSong.KiemThuDoiSoat.csproj --output BackEnd/KiemThu/UC10_DoiSoatCOD/obj/ChayKiemThu
dotnet BackEnd/KiemThu/UC10_DoiSoatCOD/obj/ChayKiemThu/LoViSong.KiemThuDoiSoat.dll
# Web cần Playwright; có thể cấu hình LOVISONG_PLAYWRIGHT và LOVISONG_BROWSER.
dotnet BackEnd/KiemThu/UC10_DoiSoatCOD/obj/ChayKiemThu/LoViSong.KiemThuDoiSoat.dll --web
dotnet build FrontEnd/Desktop/LoViSong.Desktop.csproj --output FrontEnd/Desktop/obj/ChayKiemThuUC10
dotnet BackEnd/KiemThu/UC10_DoiSoatCOD/obj/ChayKiemThu/LoViSong.KiemThuDoiSoat.dll --desktop
```

Khởi động lại API đang chạy để nạp UC-10 rồi mở Web/WinForms theo hướng dẫn dự án.
