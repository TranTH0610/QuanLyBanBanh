# Đặc tả chuẩn cơ sở dữ liệu QuanLyBanBanh

Ngày chốt: 2026-11-29. SQL Server 2022 trong Docker, database `QuanLyBanBanh`, schema `dbo`.

Đọc file này trước khi sửa database, Domain, DAL hoặc BLL có liên quan đến dữ liệu. Đây là bản đối chiếu phục vụ triển khai; nguồn thiết kế ban đầu là Chương V (mục 5.3–5.8) của `C6_Nhom07_Da_chinh_sua.docx`, bổ sung ràng buộc số lượng và lần giao từ Chương IV. Tệp nguồn trên máy: `C:/Users/gauba/Downloads/C6_Nhom07_Da_chinh_sua.docx`.

## Phạm vi và quyết định đã chốt

- 17 bảng, 104 cột, 17 khóa chính, 22 khóa ngoại, 13 khóa/chỉ mục duy nhất ngoài khóa chính.
- Không thêm bảng, cột nghiệp vụ, trigger, stored procedure hoặc view ngoài yêu cầu tạo schema.
- Người giao hàng và Admin thuộc bảng NHAN_VIEN; quyền xác thực nằm ở TAI_KHOAN.
- Nhân viên từ chối đơn dùng `TU_CHOI`; hủy đơn dùng `DA_HUY`. Đây là quyết định người dùng đã duyệt để xử lý mâu thuẫn UC-13.2 và Chương V.
- Nhiều khách có thể không nhập email. Email đã nhập phải duy nhất; thực hiện bằng filtered UNIQUE index `WHERE email IS NOT NULL`.
- Đơn giá bánh hiện hành, trong giỏ và trong đơn phải > 0; phí giao hàng có thể = 0. Quyết định này được người dùng duyệt.
- UC-06 ngày 2026-11-30: người dùng chốt phí giao cố định **25.000 đồng mỗi đơn**, do BackEnd tính. Giá bánh được kiểm tra lại lúc xác nhận, giữ tồn và tạo đơn/chi tiết/tổng COD/lịch sử khởi tạo cùng transaction; dọn mục giỏ sau thành công. Đây là quyết định nghiệp vụ, không thay schema.
- Ngày giờ dùng DATETIME2(7), trừ nhật ký quản trị dùng DATETIME2(0) đúng tài liệu. Chỉ nhật ký quản trị tự sinh created_at; các thời điểm khác do BackEnd cung cấp. Chưa thay đổi sang kiểu thời gian khác.
- Tất cả FK dùng NO ACTION; không tự xóa dây chuyền hồ sơ, đơn, lịch sử hoặc COD.
- Chỉ lưu mật khẩu tài khoản ứng dụng đã băm trong mat_khau_bam. Mật khẩu SQL Server không thuộc schema và không được lưu trong file này.

## Quy ước đọc

PK: khóa chính. FK: khóa ngoại, đích tham chiếu ở phần quan hệ bên dưới. UNIQUE: không trùng trong phạm vi bảng. NULL = Có nghĩa là được bỏ trống. IDENTITY mặc định (1,1). Tên cột là tên vật lý trong SQL Server, không phải tên thuộc tính PascalCase của Domain.

Các quy tắc được ghi rõ là CHECK cùng các tập giá trị trạng thái đã được thực thi tại DB. Quy tắc liên bảng và phân quyền nằm ở phần trách nhiệm BackEnd; không được mặc định là database đã tự kiểm soát toàn bộ nghiệp vụ.

## 1. TAI_KHOAN

Thông tin xác thực, vai trò và trạng thái truy cập.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `tai_khoan_id` | `INT IDENTITY` | Không | PK |
| `ten_dang_nhap` | `NVARCHAR(50)` | Không | NOT NULL, UNIQUE |
| `mat_khau_bam` | `NVARCHAR(255)` | Không | NOT NULL |
| `vai_tro` | `NVARCHAR(20)` | Không | NOT NULL, CHECK |
| `trang_thai` | `NVARCHAR(20)` | Không | NOT NULL, CHECK |
| `created_at` | `DATETIME2` | Không | NOT NULL |

vai_tro: KHACH_HANG / NHAN_VIEN / GIAO_HANG / ADMIN. trang_thai: ACTIVE / LOCKED / INACTIVE.

## 2. KHACH_HANG

Hồ sơ khách hàng, liên kết duy nhất tới một tài khoản.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `khach_hang_id` | `INT IDENTITY` | Không | PK |
| `tai_khoan_id` | `INT` | Không | NOT NULL, FK, UNIQUE |
| `ho_ten` | `NVARCHAR(100)` | Không | NOT NULL |
| `so_dien_thoai` | `NVARCHAR(15)` | Không | NOT NULL, UNIQUE |
| `email` | `NVARCHAR(254)` | Có | Filtered UNIQUE khi email IS NOT NULL |
| `trang_thai` | `NVARCHAR(20)` | Không | NOT NULL |

trang_thai: NORMAL / BLOCKED. Email NULL được lặp; email khác NULL phải duy nhất. BackEnd chuẩn hóa email bỏ trống thành NULL, không lưu chuỗi rỗng.

## 3. NHAN_VIEN

Hồ sơ nhân viên cửa hàng, người giao hàng hoặc Admin.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `nhan_vien_id` | `INT IDENTITY` | Không | PK |
| `tai_khoan_id` | `INT` | Không | NOT NULL, FK, UNIQUE |
| `ho_ten` | `NVARCHAR(100)` | Không | NOT NULL |
| `loai_nhan_vien` | `NVARCHAR(20)` | Không | NOT NULL |
| `so_dien_thoai` | `NVARCHAR(15)` | Không | NOT NULL, UNIQUE |
| `trang_thai` | `NVARCHAR(20)` | Không | NOT NULL |

loai_nhan_vien: CUA_HANG / GIAO_HANG / ADMIN. trang_thai: ACTIVE / INACTIVE. Số điện thoại UNIQUE trong bảng nhân viên; không bắt buộc duy nhất xuyên hai bảng hồ sơ.

## 4. DIA_CHI_GIAO

Các địa chỉ giao hàng đã lưu của khách.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `dia_chi_id` | `INT IDENTITY` | Không | PK |
| `khach_hang_id` | `INT` | Không | NOT NULL, FK |
| `nguoi_nhan` | `NVARCHAR(100)` | Không | NOT NULL |
| `so_dien_thoai_nhan` | `NVARCHAR(15)` | Không | NOT NULL |
| `dia_chi_day_du` | `NVARCHAR(300)` | Không | NOT NULL |
| `la_mac_dinh` | `BIT` | Không | NOT NULL |

la_mac_dinh là BIT do BackEnd cung cấp. Quy tắc chọn tối đa một địa chỉ mặc định cần xử lý tại BackEnd; chưa thêm chỉ mục hoặc trigger cho quy tắc này.

## 5. NHAT_KY_QUAN_TRI

Dấu vết thao tác quản trị, gắn với tài khoản thực hiện.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `nhat_ky_id` | `BIGINT IDENTITY(1,1)` | Không | PK |
| `tai_khoan_admin_id` | `INT` | Không | NOT NULL, FK |
| `hanh_dong` | `NVARCHAR(60)` | Không | NOT NULL |
| `doi_tuong` | `NVARCHAR(50)` | Không | NOT NULL |
| `doi_tuong_id` | `INT` | Có | NULL |
| `noi_dung_thay_doi` | `NVARCHAR(MAX)` | Có | NULL |
| `created_at` | `DATETIME2(0)` | Không | NOT NULL, DEFAULT SYSDATETIME() |

Chỉ created_at ở bảng này có DEFAULT SYSDATETIME(), kiểu DATETIME2(0). Không ghi mật khẩu, token hoặc thông tin bí mật vào nội dung nhật ký.

## 6. DANH_MUC_BANH

Danh mục phân loại bánh.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `danh_muc_id` | `INT IDENTITY` | Không | PK |
| `ten_danh_muc` | `NVARCHAR(100)` | Không | NOT NULL, UNIQUE |
| `mo_ta` | `NVARCHAR(255)` | Có | NULL |
| `trang_thai` | `NVARCHAR(20)` | Không | NOT NULL |

trang_thai: ACTIVE / INACTIVE.

## 7. BANH

Thông tin bánh thành phẩm và giá bán hiện hành.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `banh_id` | `INT IDENTITY` | Không | PK |
| `danh_muc_id` | `INT` | Không | NOT NULL, FK |
| `ten_banh` | `NVARCHAR(150)` | Không | NOT NULL, UNIQUE |
| `don_gia_hien_hanh` | `DECIMAL(14,2)` | Không | NOT NULL |
| `mo_ta` | `NVARCHAR(500)` | Có | NULL |
| `hinh_anh_url` | `NVARCHAR(300)` | Có | NULL |
| `trang_thai_ban` | `NVARCHAR(20)` | Không | NOT NULL |

don_gia_hien_hanh > 0. trang_thai_ban: DANG_BAN / TAM_NGUNG / HET_HANG.

## 8. TON_BANH

Số lượng hiện có và đang giữ; số khả dụng được tính, không lưu thành cột riêng.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `banh_id` | `INT` | Không | PK, FK |
| `so_luong_hien_co` | `INT` | Không | NOT NULL, CHECK >= 0 |
| `so_luong_dang_giu` | `INT` | Không | NOT NULL, CHECK >= 0 |
| `updated_at` | `DATETIME2` | Không | NOT NULL |

CHECK: 0 <= so_luong_dang_giu <= so_luong_hien_co. Khả dụng = so_luong_hien_co - so_luong_dang_giu. Dữ liệu theo tài liệu chỉ giảm hiện có khi chốt bán; BackEnd phải thống nhất cách quản lý bánh đang giao.

## 9. NHAT_KY_TON

Lịch sử biến động số lượng bánh, lý do và nhân viên nếu có.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `nhat_ky_ton_id` | `INT IDENTITY` | Không | PK |
| `banh_id` | `INT` | Không | NOT NULL, FK |
| `loai_bien_dong` | `NVARCHAR(30)` | Không | NOT NULL |
| `so_luong_thay_doi` | `INT` | Không | NOT NULL |
| `ly_do` | `NVARCHAR(255)` | Không | NOT NULL |
| `created_by_fk` | `INT` | Có | NULL, FK |
| `created_at` | `DATETIME2` | Không | NOT NULL |

loai_bien_dong: NHAP_THEM / DIEU_CHINH / HOAN_GIU / CHOT_BAN. so_luong_thay_doi được phép âm để biểu diễn điều chỉnh giảm; giữ nguyên danh sách loại biến động của Chương V.

## 10. GIO_HANG

Mỗi khách có tối đa một giỏ hàng theo UNIQUE khach_hang_id.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `gio_hang_id` | `INT IDENTITY` | Không | PK |
| `khach_hang_id` | `INT` | Không | NOT NULL, FK, UNIQUE |
| `updated_at` | `DATETIME2` | Không | NOT NULL |

UNIQUE khach_hang_id: một khách tối đa một bản ghi giỏ. Không có cột trạng thái giỏ trong tài liệu.

## 11. MUC_GIO_HANG

Các loại bánh và số lượng trong giỏ; khóa chính ghép.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `gio_hang_id` | `INT` | Không | PK, FK |
| `banh_id` | `INT` | Không | PK, FK |
| `so_luong` | `INT` | Không | NOT NULL, CHECK > 0 |
| `don_gia_tam_tinh` | `DECIMAL(14,2)` | Không | NOT NULL |

so_luong > 0; don_gia_tam_tinh > 0. Giá trong giỏ là tạm tính; BackEnd kiểm tra giá và tồn lại khi đặt đơn.

## 12. DON_HANG

Đơn mua bánh và ảnh chụp thông tin người nhận tại thời điểm đặt.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `don_hang_id` | `INT IDENTITY` | Không | PK |
| `ma_don` | `NVARCHAR(30)` | Không | NOT NULL, UNIQUE |
| `khach_hang_id` | `INT` | Không | NOT NULL, FK |
| `trang_thai_don` | `NVARCHAR(20)` | Không | NOT NULL |
| `nguoi_nhan` | `NVARCHAR(100)` | Không | NOT NULL |
| `so_dien_thoai_nhan` | `NVARCHAR(15)` | Không | NOT NULL |
| `dia_chi_giao_snapshot` | `NVARCHAR(300)` | Không | NOT NULL |
| `ghi_chu` | `NVARCHAR(255)` | Có | NULL |
| `phi_giao_hang` | `DECIMAL(14,2)` | Không | NOT NULL |
| `tong_cod` | `DECIMAL(14,2)` | Không | NOT NULL |
| `created_at` | `DATETIME2` | Không | NOT NULL |

phi_giao_hang >= 0; tong_cod >= phi_giao_hang. Tổng COD phải được BackEnd tính từ chi tiết và phí giao. CHECK chỉ kiểm tra miền giá trị, không kiểm tra tổng liên bảng.

## 13. CHI_TIET_DON

Dòng đơn hàng giữ tên và giá tại lúc đặt; khóa chính ghép.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `don_hang_id` | `INT` | Không | PK, FK |
| `banh_id` | `INT` | Không | PK, FK |
| `ten_banh_dat` | `NVARCHAR(150)` | Không | NOT NULL |
| `don_gia_dat` | `DECIMAL(14,2)` | Không | NOT NULL |
| `so_luong_dat` | `INT` | Không | NOT NULL, CHECK > 0 |
| `thanh_tien` | `DECIMAL(14,2)` | Không | NOT NULL |

so_luong_dat > 0; don_gia_dat > 0; thanh_tien = don_gia_dat * so_luong_dat. thanh_tien là cột DECIMAL thường có CHECK, không phải computed column. Giữ nguyên snapshot khi bánh thay đổi.

## 14. LICH_SU_DON

Dấu vết chuyển trạng thái; người thực hiện tham chiếu tài khoản, không phải nhân viên.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `lich_su_don_id` | `INT IDENTITY` | Không | PK |
| `don_hang_id` | `INT` | Không | NOT NULL, FK |
| `trang_thai_tu` | `NVARCHAR(20)` | Có | NULL |
| `trang_thai_den` | `NVARCHAR(20)` | Không | NOT NULL |
| `thoi_diem_chuyen` | `DATETIME2` | Không | NOT NULL |
| `nguoi_thuc_hien_fk` | `INT` | Có | NULL, FK |
| `ghi_chu` | `NVARCHAR(255)` | Có | NULL |

Trạng thái dùng cùng tập giá trị với DON_HANG. trang_thai_tu NULL cho sự kiện tạo mới; nguoi_thuc_hien_fk NULL khi hệ thống tự thực hiện.

## 15. LAN_GIAO

Mỗi lần phân công giao hàng của một đơn, bao gồm các lần giao lại.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `lan_giao_id` | `INT IDENTITY` | Không | PK |
| `don_hang_id` | `INT` | Không | NOT NULL, FK |
| `giao_hang_id` | `INT` | Không | NOT NULL, FK |
| `lan_thu` | `INT` | Không | NOT NULL |
| `ket_qua_lan_giao` | `NVARCHAR(20)` | Không | NOT NULL |
| `ly_do_that_bai` | `NVARCHAR(255)` | Có | NULL |
| `thoi_diem_ban_giao` | `DATETIME2` | Không | NOT NULL |
| `thoi_diem_ket_qua` | `DATETIME2` | Có | NULL |

lan_thu > 0; UNIQUE(don_hang_id, lan_thu). Kết quả: DANG_GIAO / THANH_CONG / THAT_BAI. THAT_BAI phải có lý do không rỗng. DANG_GIAO chưa có thời điểm kết quả; kết quả cuối phải có thời điểm >= thời điểm bàn giao.

## 16. PHIEU_THU_COD

Ghi nhận COD do người giao hàng xác nhận đã thu.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `phieu_thu_id` | `INT IDENTITY` | Không | PK |
| `lan_giao_id` | `INT` | Không | NOT NULL, FK, UNIQUE |
| `so_tien_thu` | `DECIMAL(14,2)` | Không | NOT NULL |
| `thoi_diem_thu` | `DATETIME2` | Không | NOT NULL |
| `nguoi_giao_xac_nhan` | `INT` | Không | NOT NULL, FK |

so_tien_thu >= 0; UNIQUE lan_giao_id. BackEnd còn phải bảo đảm lần giao thành công, đúng người được phân công, thu đúng tổng COD và không thu hai lần trên các lần giao của cùng một đơn.

## 17. DOI_SOAT_COD

Số tiền cửa hàng nhận từ người giao và kết quả đối chiếu; không phát sinh thêm doanh thu.

| Cột | Kiểu SQL Server | NULL | Khóa và ràng buộc gốc |
|---|---|---|---|
| `doi_soat_id` | `INT IDENTITY` | Không | PK |
| `phieu_thu_id` | `INT` | Không | NOT NULL, FK, UNIQUE |
| `so_tien_ban_giao` | `DECIMAL(14,2)` | Không | NOT NULL |
| `ket_qua_doi_soat` | `NVARCHAR(20)` | Không | NOT NULL |
| `huong_xu_ly` | `NVARCHAR(255)` | Có | NULL |
| `thoi_diem_doi_soat` | `DATETIME2` | Không | NOT NULL |
| `nguoi_doi_soat_id` | `INT` | Không | NOT NULL, FK |

so_tien_ban_giao >= 0; UNIQUE phieu_thu_id. Kết quả: DU_TIEN / THIEU_TIEN / THUA_TIEN / DANG_XU_LY. BackEnd đối chiếu số thực nhận với phiếu thu và yêu cầu hướng xử lý khi có chênh lệch.

## Quan hệ khóa ngoại

| Bảng và cột FK | Bảng và cột được tham chiếu |
|---|---|
| KHACH_HANG.tai_khoan_id | TAI_KHOAN.tai_khoan_id |
| NHAN_VIEN.tai_khoan_id | TAI_KHOAN.tai_khoan_id |
| DIA_CHI_GIAO.khach_hang_id | KHACH_HANG.khach_hang_id |
| NHAT_KY_QUAN_TRI.tai_khoan_admin_id | TAI_KHOAN.tai_khoan_id |
| BANH.danh_muc_id | DANH_MUC_BANH.danh_muc_id |
| TON_BANH.banh_id | BANH.banh_id |
| NHAT_KY_TON.banh_id | BANH.banh_id |
| NHAT_KY_TON.created_by_fk | NHAN_VIEN.nhan_vien_id |
| GIO_HANG.khach_hang_id | KHACH_HANG.khach_hang_id |
| MUC_GIO_HANG.gio_hang_id | GIO_HANG.gio_hang_id |
| MUC_GIO_HANG.banh_id | BANH.banh_id |
| DON_HANG.khach_hang_id | KHACH_HANG.khach_hang_id |
| CHI_TIET_DON.don_hang_id | DON_HANG.don_hang_id |
| CHI_TIET_DON.banh_id | BANH.banh_id |
| LICH_SU_DON.don_hang_id | DON_HANG.don_hang_id |
| LICH_SU_DON.nguoi_thuc_hien_fk | TAI_KHOAN.tai_khoan_id |
| LAN_GIAO.don_hang_id | DON_HANG.don_hang_id |
| LAN_GIAO.giao_hang_id | NHAN_VIEN.nhan_vien_id |
| PHIEU_THU_COD.lan_giao_id | LAN_GIAO.lan_giao_id |
| PHIEU_THU_COD.nguoi_giao_xac_nhan | NHAN_VIEN.nhan_vien_id |
| DOI_SOAT_COD.phieu_thu_id | PHIEU_THU_COD.phieu_thu_id |
| DOI_SOAT_COD.nguoi_doi_soat_id | NHAN_VIEN.nhan_vien_id |

UNIQUE ở hai bảng hồ sơ bảo đảm một tài khoản có tối đa một hồ sơ trong mỗi bảng. TON_BANH dùng chung PK với BANH. FK này không tự tạo dòng tồn khi thêm bánh; BackEnd phải tạo cả hai trong cùng transaction. PK ghép: MUC_GIO_HANG(gio_hang_id, banh_id), CHI_TIET_DON(don_hang_id, banh_id).

## Quy trình trạng thái và trách nhiệm BackEnd

Tập giá trị DON_HANG và LICH_SU_DON:

`CHO_XAC_NHAN`, `DA_XAC_NHAN`, `DANG_LAM`, `DANG_GIAO`, `GIAO_THAT_BAI`, `HOAN_THANH`, `DA_HUY`, `TU_CHOI`.

- Luồng chính: CHO_XAC_NHAN → DA_XAC_NHAN → DANG_LAM → DANG_GIAO → HOAN_THANH.
- Khách chỉ tự hủy đơn của mình khi CHO_XAC_NHAN → DA_HUY. Nhân viên từ chối CHO_XAC_NHAN → TU_CHOI, ghi lý do.
- DANG_LAM là lấy bánh có sẵn, kiểm tra và đóng gói; không phải sản xuất từ nguyên liệu.
- DANG_GIAO → GIAO_THAT_BAI cần lý do. Giao lại tạo LAN_GIAO mới, dùng lại đơn và chi tiết; đơn trở lại DANG_GIAO.
- Nếu sau giao thất bại khách không tiếp tục nhận: xử lý trả bánh và DA_HUY; chỉ bánh đủ điều kiện mới được đưa về khả dụng, bánh hư cần điều chỉnh hiện có. Việc đóng trường hợp không còn đủ điều kiện giao lại cần được xác định trong luồng xử lý, không tự suy ra từ CHECK.
- HOAN_THANH chỉ sau giao thành công và thu đủ COD; lưu kết quả giao, phiếu thu, chốt tồn và lịch sử trong cùng transaction. Không dựa riêng vào CHECK để cho phép chuyển trạng thái.
- Khi tạo đơn: kiểm tra số khả dụng và giữ bánh cùng transaction với tạo đơn/chi tiết; phải xử lý cạnh tranh giữa nhiều yêu cầu. Xác nhận đơn không giữ hoặc trừ thêm lần nữa.
- Khi hủy hoặc từ chối trước giao: giải phóng lượng giữ; không tăng tồn hiện có một lần nữa. Khi chốt bán: giảm cả hiện có và đang giữ.
- Tổng COD = tổng thanh_tien trong CHI_TIET_DON + phi_giao_hang. Kiểm tra dữ liệu liên bảng và chống xử lý lặp tại BLL/DAL.
- Snapshot đơn gồm người nhận, điện thoại, địa chỉ, tên bánh và đơn giá; không tự ghi đè khi sửa hồ sơ hoặc sản phẩm.
- Doanh thu chỉ từ đơn HOAN_THANH có phiếu thu COD hợp lệ, theo thoi_diem_thu; tránh cộng trùng một đơn có nhiều lần giao. DOI_SOAT_COD chỉ đối chiếu tiền bàn giao, không tạo doanh thu mới.
- BLL kiểm tra vai trò, trạng thái tài khoản, quyền sở hữu đơn, phân công người giao, sự phù hợp giữa vai_tro và loai_nhan_vien. FK chỉ kiểm tra ID có tồn tại, không xác thực vai trò.
- TAI_KHOAN và KHACH_HANG/NHAN_VIEN có các trường trạng thái khác nhau; thao tác khóa/mở phải cập nhật nhất quán trong BackEnd. Không để khách tự gán quyền.
- Ghi nhật ký quản trị cho thao tác nhạy cảm cùng transaction khi cần nhất quán. Kiểm tra định dạng điện thoại, email, chuỗi trống và lý do tại BackEnd.

## Các script và cách chạy

### Bản xuất đầy đủ ngày 2026-12-04

`Database/C6_Nhom7_DB.sql` là file cục bộ để chuyển/nộp riêng: tạo database `QuanLyBanBanh`, schema 17 bảng/104 cột và 102 dòng dữ liệu hiện có tại thời điểm xuất, gồm tài khoản, hồ sơ, bánh, đơn, tồn và COD. Giữ ID, giá trị băm mật khẩu và bộ đếm tự tăng. Không chứa mật khẩu SQL Server, khóa JWT hoặc token. File được `.gitignore` loại khỏi Git vì chứa dữ liệu cá nhân và hash; không tự có trong bản clone.

Chạy toàn bộ file bằng SSMS trên SQL Server 2022, không cần SQLCMD Mode. Database đích phải chưa tồn tại; file dừng ngay nếu đã có, không DROP/ghi đè. Schema và dữ liệu được nhập trong giao dịch; lỗi rollback phần nhập, database vừa tạo có thể còn trống. Không dùng bản xuất để nâng cấp database đang hoạt động. Cách cấu hình máy đích và đăng nhập nằm trong [hướng dẫn cài đặt](HuongDanCaiDat.md#42-cài-trên-máy-mới).

Đã kiểm tra phục hồi riêng trên database tạm: đối chiếu schema chuẩn, toàn bộ giá trị từng ô của 17 bảng, số dòng, bộ đếm ID và nhánh chặn chạy lần hai; database tạm đã dọn, không sửa database nguồn. Đây là kiểm tra xuất/phục hồi, không chạy lại bộ UC. Các script riêng dưới đây vẫn phục vụ việc tạo schema trống hoặc đối chiếu.

| File trong Database/Scripts | Chức năng |
|---|---|
| 00_CreateDatabase.sql | Tạo QuanLyBanBanh nếu chưa có |
| 01_CreateSchema.sql | Tạo bảng và các ràng buộc trong một transaction; chỉ tạo bảng chưa tồn tại |
| 02_VerifySchema.sql | So sánh 17 bảng, 104 cột (kiểu, NULL, IDENTITY, thứ tự), PK, FK, UNIQUE và trạng thái tin cậy của ràng buộc |
| 03_TestConstraints.sql | 42 trường hợp kiểm tra dữ liệu hợp lệ/không hợp lệ, rollback toàn bộ dòng thử |

Từ PowerShell tại thư mục gốc dự án, với Docker Desktop đang chạy và container dùng mật khẩu hợp lệ:

```powershell
$ErrorActionPreference = 'Stop'
docker compose up -d
if ($LASTEXITCODE -ne 0) { throw 'Docker startup failed' }
# Chờ SQL Server sẵn sàng trước khi chạy các script.
foreach ($file in @('00_CreateDatabase.sql', '01_CreateSchema.sql', '02_VerifySchema.sql', '03_TestConstraints.sql')) {
    Get-Content -Raw -LiteralPath (Join-Path 'Database/Scripts' $file) |
        docker compose exec -T sqlserver sh -c 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b'
    if ($LASTEXITCODE -ne 0) { throw "Failed: $file" }
}
```

Hoặc mở SSMS, kết nối `localhost,14330`, đăng nhập SQL Server bằng `sa` và mật khẩu trong `.env`, chạy lần lượt bốn file. Bật Trust server certificate khi phát triển cục bộ. Không chép mật khẩu vào script hay Git.

01 có thể chạy lại mà không xóa dữ liệu nhưng không phải công cụ migration: nó không tự sửa cấu trúc bảng đã tồn tại. Luôn chạy 02 và 03 sau đó; khi cần thay schema, thêm migration rõ ràng, cập nhật file này và bộ kiểm tra. Không dùng DROP hoặc reset database để khắc phục schema lệch mà chưa hỏi người dùng.

03 không để lại bản ghi thử; SQL Server vẫn có thể tăng bộ đếm IDENTITY dù rollback, nên ID không được coi là dãy liên tục. Test ràng buộc DB không thay thế test các nghiệp vụ liên bảng hoặc API chưa triển khai.

## Kết quả xác minh ban đầu

Ngày 2026-11-29: đã tạo schema trên SQL Server Docker và chạy 02 thành công: 17 bảng, 104 cột, 17 PK, 22 FK, 13 UNIQUE. 03 đạt 42 trường hợp; tất cả dòng thử được rollback. Chưa thêm dữ liệu mẫu hoặc tài khoản ứng dụng. Web, Desktop và API chưa được triển khai.

Khi sửa thiết kế sau này, cập nhật quyết định, bảng cột, quan hệ và trách nhiệm BackEnd trong file này cùng với script. File này mô tả schema đã thống nhất; nếu database thực tế lệch, báo khác biệt thay vì tự coi cấu trúc hiện tại là chuẩn mới.

## Dữ liệu mẫu đã gộp ngày 2026-11-30

Người dùng yêu cầu gộp dữ liệu mẫu cũ Web và Windows Forms vào database. Nguồn là `FrontEnd/Web/DungChung/store.js` và `FrontEnd/Desktop/DungChung/DesignData.cs`, không phải dữ liệu đã chỉnh trong localStorage hoặc bộ nhớ của ứng dụng đang mở. Bản chụp cố định nằm tại [DuLieuDaGop.json](../Database/DuLieuMau/DuLieuDaGop.json). Web cung cấp thông tin bánh/mô tả/địa chỉ/đơn; Desktop bổ sung khoản bàn giao 300.000đ cho LVS1030, thu 310.000đ, thiếu 10.000đ. LVS1031 thu 420.000đ, chưa bàn giao. Không nhập hai lần các bản ghi trùng giữa hai nguồn.

Các giá trị người dùng đã duyệt:

- Mật khẩu ban đầu cho tài khoản mẫu mới do người dùng chốt; chỉ lưu hash IdentityV3. Công cụ nhận mật khẩu qua biến môi trường cục bộ, không ghi vào mã hoặc JSON. Giữ nguyên tài khoản/mật khẩu đã có.
- Khách mới dùng `khachhang01` (Nguyễn An Nhiên), `khachhang02` (Trần Minh Anh). Nhân viên/giao hàng dùng `nhanvien01`, `giaohang01` theo nguồn gốc.
- Dòng giao thất bại dùng lý do “Nhập dữ liệu mẫu cũ: không có lý do gốc”. Thời gian giao thiếu của đơn đang giao/thất bại và thời gian đối soát dùng lúc nhập; khoản bàn giao gắn `nhanvien01`.
- Hai đơn hoàn thành dùng mốc thu COD gốc để bổ sung thời gian bàn giao/kết quả giao, tránh giao sau khi thu tiền. Ngày tạo đơn, lịch sử và thu COD gốc được giữ lại. Các mốc/historic thiếu chỉ phục vụ chuyển dữ liệu mẫu, không được coi là chứng cứ nghiệp vụ thật.
- Giữ số hiện có từ mẫu; tính lượng đang giữ theo chi tiết của đơn còn hiệu lực. Không trừ hiện có lần nữa cho đơn lịch sử đã hoàn thành, không cộng hai lần lượng giữ của Web/Desktop.

Công cụ: [NhapDuLieuMau.cs](../Database/CongCu/NhapDuLieuMau/NhapDuLieuMau.cs), project cùng thư mục. Chạy từ thư mục gốc bằng `dotnet run --project Database/CongCu/NhapDuLieuMau/LoViSong.NhapDuLieuMau.csproj` sau khi đặt `LOVISONG_MAT_KHAU_MAU` trong môi trường tiến trình. Thêm `-- --kiem-tra` để chạy thử rồi rollback. Cấu hình SQL đọc từ file cục bộ của API, không in bí mật. Công cụ dùng transaction Serializable, ánh xạ ID thật qua tên/điện thoại/mã đơn, dừng khi trùng danh tính khác nhau; không reset/xóa dữ liệu hay ghi đè hồ sơ/tài khoản đã có. Đơn đã có được bỏ qua, giữ trạng thái người dùng xử lý.

Kết quả: thêm **68 dòng** gồm 5 danh mục, 8 bánh, 8 tồn, 4 tài khoản, 2 khách, 2 nhân viên/giao hàng, 2 địa chỉ, 8 đơn, 8 chi tiết, 14 lịch sử, 4 lần giao, 2 phiếu thu và 1 đối soát. Chạy lại thêm **0 dòng**, không cộng lại tồn giữ. Không thay schema 17 bảng/104 cột; không thêm nhật ký không có trong dữ liệu gốc.

Kiểm tra riêng: chạy thử rollback, nhập chính thức, chạy lại chống trùng và [04_KiemTraDuLieuMau.sql](../Database/Scripts/04_KiemTraDuLieuMau.sql) cho đơn/tiền/tồn/COD/thời gian. Đăng nhập thật cả bốn tài khoản mới đúng vai trò; hai khách đều đọc được bốn đơn của mình và chi tiết qua API UC-08. Không chạy lại bộ kiểm tra toàn bộ UC. Nhập dữ liệu không thay thế triển khai UC. UC-09 và UC-10 hiện đã nối API thật; các màn hình UC-11 trở đi được nối khi triển khai UC tương ứng.

## Quyết định triển khai UC-10 ngày 2026-11-30

Giữ nguyên 17 bảng/104 cột. DOI_SOAT_COD lưu duy nhất một khoản cho mỗi phiếu. Khi Admin kiểm tra, người/thời điểm hiện tại được cập nhật; NHAT_KY_QUAN_TRI với hành động KIEM_TRA_COD, đối tượng DOI_SOAT_COD và ID đối soát lưu JSON trước/sau, người nhận/thời điểm bàn giao gốc và người kiểm tra. Đọc nhật ký đầu tiên để khôi phục thông tin nhận tiền ban đầu; không thêm cột để giữ lịch sử. Cập nhật và nhật ký trong cùng transaction. Không sửa tiền thu, tiền bàn giao, đơn, tồn hoặc tạo thêm doanh thu.

Đã chạy [05_BoSungHoSoAdmin.sql](../Database/Scripts/05_BoSungHoSoAdmin.sql): tài khoản CauChanToDi đã tồn tại nhưng thiếu NHAN_VIEN; bổ sung hồ sơ Quản lý cửa hàng / ADMIN / ACTIVE, điện thoại mẫu 0905678901 theo phương án đã trình bày trước yêu cầu hoàn thành. Không đổi mật khẩu hoặc tài khoản. Script không ghi đè hồ sơ đã có. Chi tiết lớp/API/kiểm tra tại [DoiSoatCOD.md](DoiSoatCOD.md).

## Quyết định UC-12 ngày 2026-11-30

Người dùng chốt doanh thu và bánh bán chạy theo ngày người giao xác nhận thu đủ COD; thống kê số đơn theo ngày tạo. Chỉ tính đơn hoàn thành có lần giao thành công, đúng người và đủ tổng COD; mỗi đơn tính một lần theo phiếu hợp lệ đầu tiên, không phụ thuộc bàn giao/đối soát. Doanh số bánh giữ giá snapshot, không gồm phí giao. Báo cáo chỉ đọc, giữ nguyên schema 17 bảng/104 cột. Chi tiết ánh xạ tại [UseCaseMapping.md](UseCaseMapping.md#uc-12-đã-triển-khai).

## Quyết định UC-13 đã được người dùng duyệt

Nhánh trả bánh: chỉ hủy sau xác nhận nhận và kiểm tra bánh trả về. Kiểm kê số hư từng loại; hoàn lượng giữ toàn bộ, chỉ giảm hiện có phần hư. NHAT_KY_TON dùng HOAN_GIU và DIEU_CHINH đúng tập giá trị hiện có, actor là NHAN_VIEN; cùng transaction với đơn/tồn/lịch sử. Chưa nhận bánh hoặc chưa thể giao lại thì giữ GIAO_THAT_BAI; được phép ghi hướng xử lý vào LICH_SU_DON với trạng thái trước/sau cùng GIAO_THAT_BAI bằng phương thức GhiHuongXuLy đã duyệt. Không thay schema 17 bảng/104 cột, không ghi đè snapshot/ghi chú khách. Từ chối trước giao dùng TU_CHOI theo quyết định trước đó. Xem [ánh xạ UC-13](UseCaseMapping.md#uc-13-đã-triển-khai).
