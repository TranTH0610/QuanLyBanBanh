-- Chỉ kiểm tra bản gộp Web/Desktop đã nhập; không sửa dữ liệu hoặc chạy lại bộ kiểm tra schema.
USE QuanLyBanBanh;
SET NOCOUNT ON;

DECLARE @DonMau TABLE (ma_don NVARCHAR(30) PRIMARY KEY);
INSERT @DonMau VALUES (N'LVS1024'),(N'LVS1025'),(N'LVS1026'),(N'LVS1027'),
    (N'LVS1028'),(N'LVS1029'),(N'LVS1030'),(N'LVS1031');

IF (SELECT COUNT(*) FROM dbo.DON_HANG d JOIN @DonMau m ON m.ma_don=d.ma_don) <> 8
    THROW 51040, N'Chưa có đủ tám đơn mẫu.', 1;

IF (SELECT COUNT(*) FROM dbo.CHI_TIET_DON c JOIN dbo.DON_HANG d ON d.don_hang_id=c.don_hang_id
    JOIN @DonMau m ON m.ma_don=d.ma_don) <> 8
    THROW 51040, N'Chi tiết đơn mẫu không đúng số lượng.', 1;

IF EXISTS (
    SELECT d.don_hang_id FROM dbo.DON_HANG d JOIN @DonMau m ON m.ma_don=d.ma_don
    JOIN dbo.CHI_TIET_DON c ON c.don_hang_id=d.don_hang_id
    GROUP BY d.don_hang_id,d.tong_cod,d.phi_giao_hang
    HAVING d.tong_cod <> SUM(c.thanh_tien)+d.phi_giao_hang
)
    THROW 51040, N'Tổng COD không bằng chi tiết cộng phí giao.', 1;

-- Lượng giữ phải bao gồm các đơn chưa kết thúc; không tăng hiện có khi nhập đơn lịch sử đã hoàn thành.
IF EXISTS (
    SELECT c.banh_id FROM dbo.CHI_TIET_DON c JOIN dbo.DON_HANG d ON d.don_hang_id=c.don_hang_id
    JOIN dbo.TON_BANH t ON t.banh_id=c.banh_id
    WHERE d.trang_thai_don NOT IN (N'HOAN_THANH',N'DA_HUY',N'TU_CHOI')
    GROUP BY c.banh_id,t.so_luong_dang_giu HAVING SUM(c.so_luong_dat) <> t.so_luong_dang_giu
)
    THROW 51040, N'Lượng giữ không khớp các đơn còn hiệu lực.', 1;

IF (SELECT COUNT(*) FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
    JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id JOIN @DonMau m ON m.ma_don=d.ma_don) <> 2
    THROW 51040, N'Chưa có đủ hai phiếu thu mẫu.', 1;

IF EXISTS (
    SELECT 1 FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
    JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id JOIN @DonMau m ON m.ma_don=d.ma_don
    WHERE p.so_tien_thu<>d.tong_cod OR d.trang_thai_don<>N'HOAN_THANH'
        OR l.ket_qua_lan_giao<>N'THANH_CONG' OR p.thoi_diem_thu<l.thoi_diem_ket_qua
        OR l.thoi_diem_ket_qua<l.thoi_diem_ban_giao
)
    THROW 51040, N'Phiếu thu/trạng thái/thời điểm mẫu chưa nhất quán.', 1;

IF NOT EXISTS (
    SELECT 1 FROM dbo.DOI_SOAT_COD s JOIN dbo.PHIEU_THU_COD p ON p.phieu_thu_id=s.phieu_thu_id
    JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
    JOIN dbo.NHAN_VIEN n ON n.nhan_vien_id=s.nguoi_doi_soat_id
    JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
    WHERE d.ma_don=N'LVS1030' AND p.so_tien_thu=310000 AND s.so_tien_ban_giao=300000
        AND s.ket_qua_doi_soat=N'THIEU_TIEN' AND a.ten_dang_nhap=N'nhanvien01'
)
    THROW 51040, N'Khoản COD bàn giao 300.000đ của Desktop chưa đúng.', 1;

SELECT d.ma_don,d.trang_thai_don,d.tong_cod FROM dbo.DON_HANG d
JOIN @DonMau m ON m.ma_don=d.ma_don ORDER BY d.ma_don;

SELECT b.ten_banh,t.so_luong_hien_co,t.so_luong_dang_giu,
    t.so_luong_hien_co-t.so_luong_dang_giu AS kha_dung
FROM dbo.BANH b JOIN dbo.TON_BANH t ON t.banh_id=b.banh_id
WHERE b.ten_banh IN (N'Strawberry Cloud',N'Berry Garden Tart',N'Chocolate Celebration',N'Little Cloud Cupcake',
    N'Chocolate Daydream',N'Butter Croissant',N'Sweet Berry Cup',N'Little Butter Bun');

PRINT N'ĐẠT: đơn/chi tiết/COD/đối soát/thời gian/lượng giữ của dữ liệu nhập mẫu.';
