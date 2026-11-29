USE [QuanLyBanBanh];
GO
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
-- Expected constraint errors must not abort the surrounding test transaction.
SET XACT_ABORT OFF;

DECLARE @suffix NVARCHAR(12) = LEFT(REPLACE(CONVERT(NVARCHAR(36), NEWID()), '-', ''), 12);
DECLARE @now DATETIME2 = SYSDATETIME();
DECLARE @a1 INT, @a2 INT, @ad INT, @aa INT, @k1 INT, @k2 INT, @driver INT, @admin INT;
DECLARE @category INT, @cake INT, @cart INT, @order INT, @delivery INT, @receipt INT;
DECLARE @passed INT = 0;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT dbo.TAI_KHOAN VALUES ('test1_' + @suffix, 'test_hash', 'KHACH_HANG', 'ACTIVE', @now);
    SET @a1 = SCOPE_IDENTITY();
    INSERT dbo.TAI_KHOAN VALUES ('test2_' + @suffix, 'test_hash', 'KHACH_HANG', 'ACTIVE', @now);
    SET @a2 = SCOPE_IDENTITY();
    INSERT dbo.TAI_KHOAN VALUES ('driver_' + @suffix, 'test_hash', 'GIAO_HANG', 'ACTIVE', @now);
    SET @ad = SCOPE_IDENTITY();
    INSERT dbo.TAI_KHOAN VALUES ('admin_' + @suffix, 'test_hash', 'ADMIN', 'ACTIVE', @now);
    SET @aa = SCOPE_IDENTITY();

    INSERT dbo.KHACH_HANG VALUES (@a1, 'Test customer 1', '1' + @suffix, NULL, 'NORMAL');
    SET @k1 = SCOPE_IDENTITY();
    INSERT dbo.KHACH_HANG VALUES (@a2, 'Test customer 2', '2' + @suffix, NULL, 'NORMAL');
    SET @k2 = SCOPE_IDENTITY();
    SET @passed += 1; -- Two customers can both have NULL email.
    UPDATE dbo.KHACH_HANG SET email = @suffix + '@example.test' WHERE khach_hang_id = @k1;

    INSERT dbo.NHAN_VIEN VALUES (@ad, 'Test driver', 'GIAO_HANG', '3' + @suffix, 'ACTIVE');
    SET @driver = SCOPE_IDENTITY();
    INSERT dbo.NHAN_VIEN VALUES (@aa, 'Test admin', 'ADMIN', '4' + @suffix, 'ACTIVE');
    SET @admin = SCOPE_IDENTITY();
    INSERT dbo.DIA_CHI_GIAO VALUES (@k1, 'Receiver', '1' + @suffix, 'Test address', 1);
    INSERT dbo.NHAT_KY_QUAN_TRI (tai_khoan_admin_id, hanh_dong, doi_tuong, doi_tuong_id, noi_dung_thay_doi)
        VALUES (@aa, 'TEST', 'BANH', NULL, NULL);
    INSERT dbo.DANH_MUC_BANH VALUES ('Category_' + @suffix, NULL, 'ACTIVE');
    SET @category = SCOPE_IDENTITY();
    INSERT dbo.BANH VALUES (@category, 'Cake_' + @suffix, 10000, NULL, NULL, 'DANG_BAN');
    SET @cake = SCOPE_IDENTITY();
    INSERT dbo.TON_BANH VALUES (@cake, 10, 2, @now);
    INSERT dbo.NHAT_KY_TON VALUES (@cake, 'NHAP_THEM', 10, 'Initial stock test', @admin, @now);
    INSERT dbo.GIO_HANG VALUES (@k1, @now);
    SET @cart = SCOPE_IDENTITY();
    INSERT dbo.MUC_GIO_HANG VALUES (@cart, @cake, 2, 10000);
    INSERT dbo.DON_HANG VALUES ('Order_' + @suffix, @k1, 'CHO_XAC_NHAN', 'Receiver', '1' + @suffix, 'Test address', NULL, 0, 20000, @now);
    SET @order = SCOPE_IDENTITY();
    INSERT dbo.CHI_TIET_DON VALUES (@order, @cake, 'Cake snapshot', 10000, 2, 20000);
    INSERT dbo.LICH_SU_DON VALUES (@order, NULL, 'CHO_XAC_NHAN', @now, NULL, 'System-created test');

    -- Both approved terminal states are valid values (transition logic belongs to BLL).
    UPDATE dbo.DON_HANG SET trang_thai_don = 'TU_CHOI' WHERE don_hang_id = @order;
    UPDATE dbo.DON_HANG SET trang_thai_don = 'DA_HUY' WHERE don_hang_id = @order;
    SET @passed += 1;

    -- Simulate a delivery failure followed by a successful retry on the SAME order.
    INSERT dbo.LAN_GIAO VALUES (@order, @driver, 1, 'THAT_BAI', 'No answer', @now, @now);
    INSERT dbo.LAN_GIAO VALUES (@order, @driver, 2, 'THANH_CONG', NULL, @now, @now);
    SET @delivery = SCOPE_IDENTITY();
    INSERT dbo.PHIEU_THU_COD VALUES (@delivery, 20000, @now, @driver);
    SET @receipt = SCOPE_IDENTITY();
    INSERT dbo.DOI_SOAT_COD VALUES (@receipt, 20000, 'DU_TIEN', NULL, @now, @admin);
    UPDATE dbo.DON_HANG SET trang_thai_don = 'HOAN_THANH' WHERE don_hang_id = @order;
    SET @passed += 1; -- A linked record has been inserted in all 17 tables.

    DECLARE @Cases TABLE (id INT IDENTITY, label NVARCHAR(100), statement NVARCHAR(MAX), expected_error INT);
    INSERT @Cases (label, statement, expected_error) VALUES
    ('Duplicate email', N'UPDATE dbo.KHACH_HANG SET email=(SELECT email FROM dbo.KHACH_HANG WHERE khach_hang_id=@k1) WHERE khach_hang_id=@k2', 2601),
    ('Duplicate login', N'UPDATE dbo.TAI_KHOAN SET ten_dang_nhap=(SELECT ten_dang_nhap FROM dbo.TAI_KHOAN WHERE tai_khoan_id=@a1) WHERE tai_khoan_id=@a2', 2627),
    ('Required receiver', N'UPDATE dbo.DON_HANG SET nguoi_nhan=NULL WHERE don_hang_id=@o', 515),
    ('Unknown account role', N'UPDATE dbo.TAI_KHOAN SET vai_tro=N''OTHER'' WHERE tai_khoan_id=@a1', 547),
    ('Unknown account state', N'UPDATE dbo.TAI_KHOAN SET trang_thai=N''OTHER'' WHERE tai_khoan_id=@a1', 547),
    ('Unknown customer state', N'UPDATE dbo.KHACH_HANG SET trang_thai=N''OTHER'' WHERE khach_hang_id=@k1', 547),
    ('Invalid staff type', N'UPDATE dbo.NHAN_VIEN SET loai_nhan_vien=N''OTHER'' WHERE nhan_vien_id=@driver', 547),
    ('Invalid staff state', N'UPDATE dbo.NHAN_VIEN SET trang_thai=N''OTHER'' WHERE nhan_vien_id=@driver', 547),
    ('Unknown category state', N'UPDATE dbo.DANH_MUC_BANH SET trang_thai=N''OTHER'' WHERE danh_muc_id=@category', 547),
    ('Unknown cake state', N'UPDATE dbo.BANH SET trang_thai_ban=N''OTHER'' WHERE banh_id=@b', 547),
    ('Zero cake price', N'UPDATE dbo.BANH SET don_gia_hien_hanh=0 WHERE banh_id=@b', 547),
    ('Negative stock', N'UPDATE dbo.TON_BANH SET so_luong_hien_co=-1 WHERE banh_id=@b', 547),
    ('Negative reserved stock', N'UPDATE dbo.TON_BANH SET so_luong_dang_giu=-1 WHERE banh_id=@b', 547),
    ('Oversold reserved stock', N'UPDATE dbo.TON_BANH SET so_luong_dang_giu=11 WHERE banh_id=@b', 547),
    ('Invalid stock log type', N'UPDATE dbo.NHAT_KY_TON SET loai_bien_dong=N''OTHER'' WHERE banh_id=@b', 547),
    ('Zero cart quantity', N'UPDATE dbo.MUC_GIO_HANG SET so_luong=0 WHERE gio_hang_id=@g', 547),
    ('Zero cart unit price', N'UPDATE dbo.MUC_GIO_HANG SET don_gia_tam_tinh=0 WHERE gio_hang_id=@g', 547),
    ('Duplicate cart item', N'INSERT dbo.MUC_GIO_HANG VALUES (@g,@b,1,10000)', 2627),
    ('Unknown order state', N'UPDATE dbo.DON_HANG SET trang_thai_don=N''OTHER'' WHERE don_hang_id=@o', 547),
    ('Negative delivery fee', N'UPDATE dbo.DON_HANG SET phi_giao_hang=-1 WHERE don_hang_id=@o', 547),
    ('COD less than delivery fee', N'UPDATE dbo.DON_HANG SET phi_giao_hang=30000 WHERE don_hang_id=@o', 547),
    ('Zero ordered quantity', N'UPDATE dbo.CHI_TIET_DON SET so_luong_dat=0 WHERE don_hang_id=@o', 547),
    ('Zero ordered unit price', N'UPDATE dbo.CHI_TIET_DON SET don_gia_dat=0 WHERE don_hang_id=@o', 547),
    ('Wrong line total', N'UPDATE dbo.CHI_TIET_DON SET thanh_tien=1 WHERE don_hang_id=@o', 547),
    ('Duplicate order item', N'INSERT dbo.CHI_TIET_DON VALUES (@o,@b,N''Snapshot'',10000,1,10000)', 2627),
    ('History FK points to account', N'UPDATE dbo.LICH_SU_DON SET nguoi_thuc_hien_fk=-2147483648 WHERE don_hang_id=@o', 547),
    ('Unknown history origin', N'UPDATE dbo.LICH_SU_DON SET trang_thai_tu=N''OTHER'' WHERE don_hang_id=@o', 547),
    ('Unknown history destination', N'UPDATE dbo.LICH_SU_DON SET trang_thai_den=N''OTHER'' WHERE don_hang_id=@o', 547),
    ('Zero delivery attempt', N'UPDATE dbo.LAN_GIAO SET lan_thu=0 WHERE lan_giao_id=@d', 547),
    ('Duplicate delivery attempt', N'UPDATE dbo.LAN_GIAO SET lan_thu=1 WHERE lan_giao_id=@d', 2627),
    ('Unknown delivery result', N'UPDATE dbo.LAN_GIAO SET ket_qua_lan_giao=N''OTHER'' WHERE lan_giao_id=@d', 547),
    ('Failure without reason', N'UPDATE dbo.LAN_GIAO SET ket_qua_lan_giao=N''THAT_BAI'',ly_do_that_bai=NULL WHERE lan_giao_id=@d', 547),
    ('Result without timestamp', N'UPDATE dbo.LAN_GIAO SET thoi_diem_ket_qua=NULL WHERE lan_giao_id=@d', 547),
    ('Duplicate COD receipt', N'INSERT dbo.PHIEU_THU_COD SELECT lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan FROM dbo.PHIEU_THU_COD WHERE phieu_thu_id=@p', 2627),
    ('Negative COD receipt', N'UPDATE dbo.PHIEU_THU_COD SET so_tien_thu=-1 WHERE phieu_thu_id=@p', 547),
    ('Duplicate reconciliation', N'INSERT dbo.DOI_SOAT_COD SELECT phieu_thu_id,so_tien_ban_giao,ket_qua_doi_soat,huong_xu_ly,thoi_diem_doi_soat,nguoi_doi_soat_id FROM dbo.DOI_SOAT_COD WHERE phieu_thu_id=@p', 2627),
    ('Negative handed-over money', N'UPDATE dbo.DOI_SOAT_COD SET so_tien_ban_giao=-1 WHERE phieu_thu_id=@p', 547),
    ('Unknown reconciliation result', N'UPDATE dbo.DOI_SOAT_COD SET ket_qua_doi_soat=N''OTHER'' WHERE phieu_thu_id=@p', 547),
    ('No cascading customer deletion', N'DELETE dbo.KHACH_HANG WHERE khach_hang_id=@k1', 547);

    DECLARE @i INT = 1, @count INT = (SELECT COUNT(*) FROM @Cases);
    DECLARE @label NVARCHAR(100), @statement NVARCHAR(MAX), @expected INT, @actual INT, @message NVARCHAR(2048);
    WHILE @i <= @count
    BEGIN
        SELECT @label = label, @statement = statement, @expected = expected_error FROM @Cases WHERE id = @i;
        SET @actual = 0;
        SAVE TRANSACTION InvalidCase;
        BEGIN TRY
            EXEC sys.sp_executesql @statement,
                N'@a1 INT,@a2 INT,@k1 INT,@k2 INT,@driver INT,@category INT,@b INT,@g INT,@o INT,@d INT,@p INT',
                @a1,@a2,@k1,@k2,@driver,@category,@cake,@cart,@order,@delivery,@receipt;
        END TRY
        BEGIN CATCH
            SET @actual = ERROR_NUMBER();
        END CATCH;
        IF XACT_STATE() <> 1 THROW 51100, 'Test transaction became uncommittable.', 1;
        ROLLBACK TRANSACTION InvalidCase;
        IF @actual <> @expected
        BEGIN
            SET @message = CONCAT('FAIL: ', @label, '; expected error ', @expected, ', actual ', @actual);
            THROW 51101, @message, 1;
        END;
        SET @passed += 1;
        SET @i += 1;
    END;

    ROLLBACK TRANSACTION;
    SELECT @passed AS passed_cases, 'All test rows rolled back' AS result;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
