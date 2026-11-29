USE [QuanLyBanBanh];
GO
SET NOCOUNT ON;
-- Expected columns come from the source document, not from the CREATE script.
DECLARE @Expected TABLE (
    table_name SYSNAME, column_name SYSNAME, sql_type NVARCHAR(80),
    is_nullable BIT, is_identity BIT, ordinal INT
);
INSERT INTO @Expected VALUES
(N'TAI_KHOAN', N'tai_khoan_id', N'int', 0, 1, 1),
(N'TAI_KHOAN', N'ten_dang_nhap', N'nvarchar(50)', 0, 0, 2),
(N'TAI_KHOAN', N'mat_khau_bam', N'nvarchar(255)', 0, 0, 3),
(N'TAI_KHOAN', N'vai_tro', N'nvarchar(20)', 0, 0, 4),
(N'TAI_KHOAN', N'trang_thai', N'nvarchar(20)', 0, 0, 5),
(N'TAI_KHOAN', N'created_at', N'datetime2(7)', 0, 0, 6),
(N'KHACH_HANG', N'khach_hang_id', N'int', 0, 1, 1),
(N'KHACH_HANG', N'tai_khoan_id', N'int', 0, 0, 2),
(N'KHACH_HANG', N'ho_ten', N'nvarchar(100)', 0, 0, 3),
(N'KHACH_HANG', N'so_dien_thoai', N'nvarchar(15)', 0, 0, 4),
(N'KHACH_HANG', N'email', N'nvarchar(254)', 1, 0, 5),
(N'KHACH_HANG', N'trang_thai', N'nvarchar(20)', 0, 0, 6),
(N'NHAN_VIEN', N'nhan_vien_id', N'int', 0, 1, 1),
(N'NHAN_VIEN', N'tai_khoan_id', N'int', 0, 0, 2),
(N'NHAN_VIEN', N'ho_ten', N'nvarchar(100)', 0, 0, 3),
(N'NHAN_VIEN', N'loai_nhan_vien', N'nvarchar(20)', 0, 0, 4),
(N'NHAN_VIEN', N'so_dien_thoai', N'nvarchar(15)', 0, 0, 5),
(N'NHAN_VIEN', N'trang_thai', N'nvarchar(20)', 0, 0, 6),
(N'DIA_CHI_GIAO', N'dia_chi_id', N'int', 0, 1, 1),
(N'DIA_CHI_GIAO', N'khach_hang_id', N'int', 0, 0, 2),
(N'DIA_CHI_GIAO', N'nguoi_nhan', N'nvarchar(100)', 0, 0, 3),
(N'DIA_CHI_GIAO', N'so_dien_thoai_nhan', N'nvarchar(15)', 0, 0, 4),
(N'DIA_CHI_GIAO', N'dia_chi_day_du', N'nvarchar(300)', 0, 0, 5),
(N'DIA_CHI_GIAO', N'la_mac_dinh', N'bit', 0, 0, 6),
(N'NHAT_KY_QUAN_TRI', N'nhat_ky_id', N'bigint', 0, 1, 1),
(N'NHAT_KY_QUAN_TRI', N'tai_khoan_admin_id', N'int', 0, 0, 2),
(N'NHAT_KY_QUAN_TRI', N'hanh_dong', N'nvarchar(60)', 0, 0, 3),
(N'NHAT_KY_QUAN_TRI', N'doi_tuong', N'nvarchar(50)', 0, 0, 4),
(N'NHAT_KY_QUAN_TRI', N'doi_tuong_id', N'int', 1, 0, 5),
(N'NHAT_KY_QUAN_TRI', N'noi_dung_thay_doi', N'nvarchar(max)', 1, 0, 6),
(N'NHAT_KY_QUAN_TRI', N'created_at', N'datetime2(0)', 0, 0, 7),
(N'DANH_MUC_BANH', N'danh_muc_id', N'int', 0, 1, 1),
(N'DANH_MUC_BANH', N'ten_danh_muc', N'nvarchar(100)', 0, 0, 2),
(N'DANH_MUC_BANH', N'mo_ta', N'nvarchar(255)', 1, 0, 3),
(N'DANH_MUC_BANH', N'trang_thai', N'nvarchar(20)', 0, 0, 4),
(N'BANH', N'banh_id', N'int', 0, 1, 1),
(N'BANH', N'danh_muc_id', N'int', 0, 0, 2),
(N'BANH', N'ten_banh', N'nvarchar(150)', 0, 0, 3),
(N'BANH', N'don_gia_hien_hanh', N'decimal(14,2)', 0, 0, 4),
(N'BANH', N'mo_ta', N'nvarchar(500)', 1, 0, 5),
(N'BANH', N'hinh_anh_url', N'nvarchar(300)', 1, 0, 6),
(N'BANH', N'trang_thai_ban', N'nvarchar(20)', 0, 0, 7),
(N'TON_BANH', N'banh_id', N'int', 0, 0, 1),
(N'TON_BANH', N'so_luong_hien_co', N'int', 0, 0, 2),
(N'TON_BANH', N'so_luong_dang_giu', N'int', 0, 0, 3),
(N'TON_BANH', N'updated_at', N'datetime2(7)', 0, 0, 4),
(N'NHAT_KY_TON', N'nhat_ky_ton_id', N'int', 0, 1, 1),
(N'NHAT_KY_TON', N'banh_id', N'int', 0, 0, 2),
(N'NHAT_KY_TON', N'loai_bien_dong', N'nvarchar(30)', 0, 0, 3),
(N'NHAT_KY_TON', N'so_luong_thay_doi', N'int', 0, 0, 4),
(N'NHAT_KY_TON', N'ly_do', N'nvarchar(255)', 0, 0, 5),
(N'NHAT_KY_TON', N'created_by_fk', N'int', 1, 0, 6),
(N'NHAT_KY_TON', N'created_at', N'datetime2(7)', 0, 0, 7),
(N'GIO_HANG', N'gio_hang_id', N'int', 0, 1, 1),
(N'GIO_HANG', N'khach_hang_id', N'int', 0, 0, 2),
(N'GIO_HANG', N'updated_at', N'datetime2(7)', 0, 0, 3),
(N'MUC_GIO_HANG', N'gio_hang_id', N'int', 0, 0, 1),
(N'MUC_GIO_HANG', N'banh_id', N'int', 0, 0, 2),
(N'MUC_GIO_HANG', N'so_luong', N'int', 0, 0, 3),
(N'MUC_GIO_HANG', N'don_gia_tam_tinh', N'decimal(14,2)', 0, 0, 4),
(N'DON_HANG', N'don_hang_id', N'int', 0, 1, 1),
(N'DON_HANG', N'ma_don', N'nvarchar(30)', 0, 0, 2),
(N'DON_HANG', N'khach_hang_id', N'int', 0, 0, 3),
(N'DON_HANG', N'trang_thai_don', N'nvarchar(20)', 0, 0, 4),
(N'DON_HANG', N'nguoi_nhan', N'nvarchar(100)', 0, 0, 5),
(N'DON_HANG', N'so_dien_thoai_nhan', N'nvarchar(15)', 0, 0, 6),
(N'DON_HANG', N'dia_chi_giao_snapshot', N'nvarchar(300)', 0, 0, 7),
(N'DON_HANG', N'ghi_chu', N'nvarchar(255)', 1, 0, 8),
(N'DON_HANG', N'phi_giao_hang', N'decimal(14,2)', 0, 0, 9),
(N'DON_HANG', N'tong_cod', N'decimal(14,2)', 0, 0, 10),
(N'DON_HANG', N'created_at', N'datetime2(7)', 0, 0, 11),
(N'CHI_TIET_DON', N'don_hang_id', N'int', 0, 0, 1),
(N'CHI_TIET_DON', N'banh_id', N'int', 0, 0, 2),
(N'CHI_TIET_DON', N'ten_banh_dat', N'nvarchar(150)', 0, 0, 3),
(N'CHI_TIET_DON', N'don_gia_dat', N'decimal(14,2)', 0, 0, 4),
(N'CHI_TIET_DON', N'so_luong_dat', N'int', 0, 0, 5),
(N'CHI_TIET_DON', N'thanh_tien', N'decimal(14,2)', 0, 0, 6),
(N'LICH_SU_DON', N'lich_su_don_id', N'int', 0, 1, 1),
(N'LICH_SU_DON', N'don_hang_id', N'int', 0, 0, 2),
(N'LICH_SU_DON', N'trang_thai_tu', N'nvarchar(20)', 1, 0, 3),
(N'LICH_SU_DON', N'trang_thai_den', N'nvarchar(20)', 0, 0, 4),
(N'LICH_SU_DON', N'thoi_diem_chuyen', N'datetime2(7)', 0, 0, 5),
(N'LICH_SU_DON', N'nguoi_thuc_hien_fk', N'int', 1, 0, 6),
(N'LICH_SU_DON', N'ghi_chu', N'nvarchar(255)', 1, 0, 7),
(N'LAN_GIAO', N'lan_giao_id', N'int', 0, 1, 1),
(N'LAN_GIAO', N'don_hang_id', N'int', 0, 0, 2),
(N'LAN_GIAO', N'giao_hang_id', N'int', 0, 0, 3),
(N'LAN_GIAO', N'lan_thu', N'int', 0, 0, 4),
(N'LAN_GIAO', N'ket_qua_lan_giao', N'nvarchar(20)', 0, 0, 5),
(N'LAN_GIAO', N'ly_do_that_bai', N'nvarchar(255)', 1, 0, 6),
(N'LAN_GIAO', N'thoi_diem_ban_giao', N'datetime2(7)', 0, 0, 7),
(N'LAN_GIAO', N'thoi_diem_ket_qua', N'datetime2(7)', 1, 0, 8),
(N'PHIEU_THU_COD', N'phieu_thu_id', N'int', 0, 1, 1),
(N'PHIEU_THU_COD', N'lan_giao_id', N'int', 0, 0, 2),
(N'PHIEU_THU_COD', N'so_tien_thu', N'decimal(14,2)', 0, 0, 3),
(N'PHIEU_THU_COD', N'thoi_diem_thu', N'datetime2(7)', 0, 0, 4),
(N'PHIEU_THU_COD', N'nguoi_giao_xac_nhan', N'int', 0, 0, 5),
(N'DOI_SOAT_COD', N'doi_soat_id', N'int', 0, 1, 1),
(N'DOI_SOAT_COD', N'phieu_thu_id', N'int', 0, 0, 2),
(N'DOI_SOAT_COD', N'so_tien_ban_giao', N'decimal(14,2)', 0, 0, 3),
(N'DOI_SOAT_COD', N'ket_qua_doi_soat', N'nvarchar(20)', 0, 0, 4),
(N'DOI_SOAT_COD', N'huong_xu_ly', N'nvarchar(255)', 1, 0, 5),
(N'DOI_SOAT_COD', N'thoi_diem_doi_soat', N'datetime2(7)', 0, 0, 6),
(N'DOI_SOAT_COD', N'nguoi_doi_soat_id', N'int', 0, 0, 7)
;
DECLARE @Actual TABLE (
    table_name SYSNAME, column_name SYSNAME, sql_type NVARCHAR(80),
    is_nullable BIT, is_identity BIT, ordinal INT
);
INSERT INTO @Actual
SELECT t.name, c.name,
    CASE WHEN ty.name = 'nvarchar' THEN 'nvarchar(' + CASE WHEN c.max_length = -1 THEN 'max' ELSE CONVERT(VARCHAR(10), c.max_length / 2) END + ')'
         WHEN ty.name = 'decimal' THEN 'decimal(' + CONVERT(VARCHAR(10), c.precision) + ',' + CONVERT(VARCHAR(10), c.scale) + ')'
         WHEN ty.name = 'datetime2' THEN 'datetime2(' + CONVERT(VARCHAR(10), c.scale) + ')'
         ELSE ty.name END,
    c.is_nullable, c.is_identity, c.column_id
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
WHERE s.name = 'dbo' AND t.is_ms_shipped = 0;

IF EXISTS (SELECT * FROM @Expected EXCEPT SELECT * FROM @Actual)
   OR EXISTS (SELECT * FROM @Actual EXCEPT SELECT * FROM @Expected)
BEGIN
    SELECT 'MISSING_OR_DIFFERENT' AS difference, d.* FROM (SELECT * FROM @Expected EXCEPT SELECT * FROM @Actual) d;
    SELECT 'EXTRA_OR_DIFFERENT' AS difference, d.* FROM (SELECT * FROM @Actual EXCEPT SELECT * FROM @Expected) d;
    THROW 51000, 'Column schema differs from the source document.', 1;
END;

DECLARE @ExpectedPK TABLE (table_name SYSNAME, columns_csv NVARCHAR(500));
INSERT INTO @ExpectedPK VALUES
(N'TAI_KHOAN', N'tai_khoan_id'),
(N'KHACH_HANG', N'khach_hang_id'),
(N'NHAN_VIEN', N'nhan_vien_id'),
(N'DIA_CHI_GIAO', N'dia_chi_id'),
(N'NHAT_KY_QUAN_TRI', N'nhat_ky_id'),
(N'DANH_MUC_BANH', N'danh_muc_id'),
(N'BANH', N'banh_id'),
(N'TON_BANH', N'banh_id'),
(N'NHAT_KY_TON', N'nhat_ky_ton_id'),
(N'GIO_HANG', N'gio_hang_id'),
(N'MUC_GIO_HANG', N'gio_hang_id,banh_id'),
(N'DON_HANG', N'don_hang_id'),
(N'CHI_TIET_DON', N'don_hang_id,banh_id'),
(N'LICH_SU_DON', N'lich_su_don_id'),
(N'LAN_GIAO', N'lan_giao_id'),
(N'PHIEU_THU_COD', N'phieu_thu_id'),
(N'DOI_SOAT_COD', N'doi_soat_id')
;
DECLARE @ActualPK TABLE (table_name SYSNAME, columns_csv NVARCHAR(500));
INSERT INTO @ActualPK
SELECT t.name, STRING_AGG(CONVERT(NVARCHAR(MAX), c.name), ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
JOIN sys.indexes i ON i.object_id = t.object_id AND i.is_primary_key = 1
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE s.name = 'dbo'
GROUP BY t.name;
IF EXISTS (SELECT * FROM @ExpectedPK EXCEPT SELECT * FROM @ActualPK)
   OR EXISTS (SELECT * FROM @ActualPK EXCEPT SELECT * FROM @ExpectedPK)
    THROW 51001, 'Primary keys differ from the source document.', 1;

DECLARE @ExpectedFK TABLE (child_table SYSNAME, child_column SYSNAME, parent_table SYSNAME, parent_column SYSNAME);
INSERT INTO @ExpectedFK VALUES
('KHACH_HANG','tai_khoan_id','TAI_KHOAN','tai_khoan_id'),
('NHAN_VIEN','tai_khoan_id','TAI_KHOAN','tai_khoan_id'),
('DIA_CHI_GIAO','khach_hang_id','KHACH_HANG','khach_hang_id'),
('NHAT_KY_QUAN_TRI','tai_khoan_admin_id','TAI_KHOAN','tai_khoan_id'),
('BANH','danh_muc_id','DANH_MUC_BANH','danh_muc_id'),
('TON_BANH','banh_id','BANH','banh_id'),
('NHAT_KY_TON','banh_id','BANH','banh_id'),
('NHAT_KY_TON','created_by_fk','NHAN_VIEN','nhan_vien_id'),
('GIO_HANG','khach_hang_id','KHACH_HANG','khach_hang_id'),
('MUC_GIO_HANG','gio_hang_id','GIO_HANG','gio_hang_id'),
('MUC_GIO_HANG','banh_id','BANH','banh_id'),
('DON_HANG','khach_hang_id','KHACH_HANG','khach_hang_id'),
('CHI_TIET_DON','don_hang_id','DON_HANG','don_hang_id'),
('CHI_TIET_DON','banh_id','BANH','banh_id'),
('LICH_SU_DON','don_hang_id','DON_HANG','don_hang_id'),
('LICH_SU_DON','nguoi_thuc_hien_fk','TAI_KHOAN','tai_khoan_id'),
('LAN_GIAO','don_hang_id','DON_HANG','don_hang_id'),
('LAN_GIAO','giao_hang_id','NHAN_VIEN','nhan_vien_id'),
('PHIEU_THU_COD','lan_giao_id','LAN_GIAO','lan_giao_id'),
('PHIEU_THU_COD','nguoi_giao_xac_nhan','NHAN_VIEN','nhan_vien_id'),
('DOI_SOAT_COD','phieu_thu_id','PHIEU_THU_COD','phieu_thu_id'),
('DOI_SOAT_COD','nguoi_doi_soat_id','NHAN_VIEN','nhan_vien_id');
DECLARE @ActualFK TABLE (child_table SYSNAME, child_column SYSNAME, parent_table SYSNAME, parent_column SYSNAME);
INSERT INTO @ActualFK
SELECT OBJECT_NAME(f.parent_object_id), COL_NAME(f.parent_object_id, f.parent_column_id),
       OBJECT_NAME(f.referenced_object_id), COL_NAME(f.referenced_object_id, f.referenced_column_id)
FROM sys.foreign_key_columns f
JOIN sys.tables t ON t.object_id = f.parent_object_id
WHERE SCHEMA_NAME(t.schema_id) = 'dbo';
IF EXISTS (SELECT * FROM @ExpectedFK EXCEPT SELECT * FROM @ActualFK)
   OR EXISTS (SELECT * FROM @ActualFK EXCEPT SELECT * FROM @ExpectedFK)
    THROW 51002, 'Foreign keys differ from the source document.', 1;

DECLARE @ExpectedUnique TABLE (table_name SYSNAME, columns_csv NVARCHAR(500));
INSERT INTO @ExpectedUnique VALUES
('TAI_KHOAN','ten_dang_nhap'),
('KHACH_HANG','tai_khoan_id'), ('KHACH_HANG','so_dien_thoai'), ('KHACH_HANG','email'),
('NHAN_VIEN','tai_khoan_id'), ('NHAN_VIEN','so_dien_thoai'),
('DANH_MUC_BANH','ten_danh_muc'), ('BANH','ten_banh'),
('GIO_HANG','khach_hang_id'), ('DON_HANG','ma_don'),
('LAN_GIAO','don_hang_id,lan_thu'),
('PHIEU_THU_COD','lan_giao_id'), ('DOI_SOAT_COD','phieu_thu_id');
DECLARE @ActualUnique TABLE (table_name SYSNAME, columns_csv NVARCHAR(500));
INSERT INTO @ActualUnique
SELECT t.name, STRING_AGG(CONVERT(NVARCHAR(MAX), c.name), ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
FROM sys.tables t
JOIN sys.indexes i ON i.object_id = t.object_id AND i.is_unique = 1 AND i.is_primary_key = 0 AND i.is_disabled = 0
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE SCHEMA_NAME(t.schema_id) = 'dbo'
GROUP BY t.name, i.index_id;
IF EXISTS (SELECT * FROM @ExpectedUnique EXCEPT SELECT * FROM @ActualUnique)
   OR EXISTS (SELECT * FROM @ActualUnique EXCEPT SELECT * FROM @ExpectedUnique)
    THROW 51003, 'Unique keys differ from the specification.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.KHACH_HANG') AND name = 'UX_KHACH_HANG_email' AND has_filter = 1 AND is_unique = 1 AND is_disabled = 0)
    THROW 51004, 'Nullable email requires a filtered unique index.', 1;
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE is_disabled = 1 OR is_not_trusted = 1 OR delete_referential_action <> 0 OR update_referential_action <> 0)
   OR EXISTS (SELECT 1 FROM sys.check_constraints WHERE is_disabled = 1 OR is_not_trusted = 1)
    THROW 51005, 'Constraints must be enabled and trusted; cascading actions are not part of this schema.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id = OBJECT_ID('dbo.NHAT_KY_QUAN_TRI') AND COL_NAME(parent_object_id,parent_column_id) = 'created_at' AND definition LIKE '%sysdatetime%')
    THROW 51006, 'Missing administration log timestamp default.', 1;

SELECT (SELECT COUNT(DISTINCT table_name) FROM @Actual) AS table_count,
       (SELECT COUNT(*) FROM @Actual) AS column_count,
       (SELECT COUNT(*) FROM @ActualPK) AS primary_key_count,
       (SELECT COUNT(*) FROM @ActualFK) AS foreign_key_count,
       (SELECT COUNT(*) FROM @ActualUnique) AS unique_key_count;
PRINT 'PASS: source columns, primary keys, foreign keys, unique keys and constraint status.';
GO