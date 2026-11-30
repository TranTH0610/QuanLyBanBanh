-- Bổ sung hồ sơ còn thiếu cho tài khoản Admin đã có, không thay mật khẩu/tài khoản hoặc schema.
USE QuanLyBanBanh;
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @TaiKhoan INT;
SELECT @TaiKhoan=tai_khoan_id FROM dbo.TAI_KHOAN WITH (UPDLOCK,HOLDLOCK)
WHERE ten_dang_nhap=N'CauChanToDi' AND vai_tro=N'ADMIN';
IF @TaiKhoan IS NULL
    THROW 51050,N'Không tìm thấy tài khoản Admin CauChanToDi. Không tự tạo hoặc đổi mật khẩu.',1;
IF NOT EXISTS (SELECT 1 FROM dbo.NHAN_VIEN WHERE tai_khoan_id=@TaiKhoan)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.NHAN_VIEN WHERE so_dien_thoai=N'0905678901')
        THROW 51050,N'Số điện thoại hồ sơ mẫu đã thuộc nhân viên khác. Chưa thêm hồ sơ.',1;
    INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
    VALUES(@TaiKhoan,N'Quản lý cửa hàng',N'ADMIN',N'0905678901',N'ACTIVE');
    PRINT N'Đã bổ sung hồ sơ Admin, giữ nguyên tài khoản và mật khẩu.';
END
ELSE PRINT N'Hồ sơ Admin đã có, không ghi đè.';
COMMIT;
