USE [QuanLyBanBanh];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

-- Source: Chapter V of C6_Nhom07_Da_chinh_sua.docx.
-- Approved decisions: TU_CHOI differs from DA_HUY; nullable email uses a
-- filtered unique index; cake prices > 0 and delivery fee >= 0.
-- Creates missing tables only. Does not alter or delete existing data.
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.TAI_KHOAN', N'U') IS NULL
    CREATE TABLE dbo.TAI_KHOAN (
        tai_khoan_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TAI_KHOAN PRIMARY KEY,
        ten_dang_nhap NVARCHAR(50) NOT NULL,
        mat_khau_bam NVARCHAR(255) NOT NULL,
        vai_tro NVARCHAR(20) NOT NULL,
        trang_thai NVARCHAR(20) NOT NULL,
        created_at DATETIME2 NOT NULL,
        CONSTRAINT UQ_TAI_KHOAN_ten_dang_nhap UNIQUE (ten_dang_nhap),
        CONSTRAINT CK_TAI_KHOAN_vai_tro CHECK (vai_tro IN (N'KHACH_HANG', N'NHAN_VIEN', N'GIAO_HANG', N'ADMIN')),
        CONSTRAINT CK_TAI_KHOAN_trang_thai CHECK (trang_thai IN (N'ACTIVE', N'LOCKED', N'INACTIVE'))
    );

    IF OBJECT_ID(N'dbo.KHACH_HANG', N'U') IS NULL
    CREATE TABLE dbo.KHACH_HANG (
        khach_hang_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_KHACH_HANG PRIMARY KEY,
        tai_khoan_id INT NOT NULL,
        ho_ten NVARCHAR(100) NOT NULL,
        so_dien_thoai NVARCHAR(15) NOT NULL,
        email NVARCHAR(254) NULL,
        trang_thai NVARCHAR(20) NOT NULL,
        CONSTRAINT FK_KHACH_HANG_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(tai_khoan_id),
        CONSTRAINT UQ_KHACH_HANG_tai_khoan UNIQUE (tai_khoan_id),
        CONSTRAINT UQ_KHACH_HANG_so_dien_thoai UNIQUE (so_dien_thoai),
        CONSTRAINT CK_KHACH_HANG_trang_thai CHECK (trang_thai IN (N'NORMAL', N'BLOCKED'))
    );
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.KHACH_HANG') AND name = N'UX_KHACH_HANG_email')
        CREATE UNIQUE INDEX UX_KHACH_HANG_email ON dbo.KHACH_HANG(email) WHERE email IS NOT NULL;

    IF OBJECT_ID(N'dbo.NHAN_VIEN', N'U') IS NULL
    CREATE TABLE dbo.NHAN_VIEN (
        nhan_vien_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NHAN_VIEN PRIMARY KEY,
        tai_khoan_id INT NOT NULL,
        ho_ten NVARCHAR(100) NOT NULL,
        loai_nhan_vien NVARCHAR(20) NOT NULL,
        so_dien_thoai NVARCHAR(15) NOT NULL,
        trang_thai NVARCHAR(20) NOT NULL,
        CONSTRAINT FK_NHAN_VIEN_TAI_KHOAN FOREIGN KEY (tai_khoan_id) REFERENCES dbo.TAI_KHOAN(tai_khoan_id),
        CONSTRAINT UQ_NHAN_VIEN_tai_khoan UNIQUE (tai_khoan_id),
        CONSTRAINT UQ_NHAN_VIEN_so_dien_thoai UNIQUE (so_dien_thoai),
        CONSTRAINT CK_NHAN_VIEN_loai CHECK (loai_nhan_vien IN (N'CUA_HANG', N'GIAO_HANG', N'ADMIN')),
        CONSTRAINT CK_NHAN_VIEN_trang_thai CHECK (trang_thai IN (N'ACTIVE', N'INACTIVE'))
    );

    IF OBJECT_ID(N'dbo.DIA_CHI_GIAO', N'U') IS NULL
    CREATE TABLE dbo.DIA_CHI_GIAO (
        dia_chi_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DIA_CHI_GIAO PRIMARY KEY,
        khach_hang_id INT NOT NULL,
        nguoi_nhan NVARCHAR(100) NOT NULL,
        so_dien_thoai_nhan NVARCHAR(15) NOT NULL,
        dia_chi_day_du NVARCHAR(300) NOT NULL,
        la_mac_dinh BIT NOT NULL,
        CONSTRAINT FK_DIA_CHI_GIAO_KHACH_HANG FOREIGN KEY (khach_hang_id) REFERENCES dbo.KHACH_HANG(khach_hang_id)
    );

    IF OBJECT_ID(N'dbo.NHAT_KY_QUAN_TRI', N'U') IS NULL
    CREATE TABLE dbo.NHAT_KY_QUAN_TRI (
        nhat_ky_id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NHAT_KY_QUAN_TRI PRIMARY KEY,
        tai_khoan_admin_id INT NOT NULL,
        hanh_dong NVARCHAR(60) NOT NULL,
        doi_tuong NVARCHAR(50) NOT NULL,
        doi_tuong_id INT NULL,
        noi_dung_thay_doi NVARCHAR(MAX) NULL,
        created_at DATETIME2(0) NOT NULL CONSTRAINT DF_NHAT_KY_QUAN_TRI_created_at DEFAULT SYSDATETIME(),
        CONSTRAINT FK_NHAT_KY_QUAN_TRI_TAI_KHOAN FOREIGN KEY (tai_khoan_admin_id) REFERENCES dbo.TAI_KHOAN(tai_khoan_id)
    );

    IF OBJECT_ID(N'dbo.DANH_MUC_BANH', N'U') IS NULL
    CREATE TABLE dbo.DANH_MUC_BANH (
        danh_muc_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DANH_MUC_BANH PRIMARY KEY,
        ten_danh_muc NVARCHAR(100) NOT NULL,
        mo_ta NVARCHAR(255) NULL,
        trang_thai NVARCHAR(20) NOT NULL,
        CONSTRAINT UQ_DANH_MUC_BANH_ten UNIQUE (ten_danh_muc),
        CONSTRAINT CK_DANH_MUC_BANH_trang_thai CHECK (trang_thai IN (N'ACTIVE', N'INACTIVE'))
    );

    IF OBJECT_ID(N'dbo.BANH', N'U') IS NULL
    CREATE TABLE dbo.BANH (
        banh_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BANH PRIMARY KEY,
        danh_muc_id INT NOT NULL,
        ten_banh NVARCHAR(150) NOT NULL,
        don_gia_hien_hanh DECIMAL(14,2) NOT NULL,
        mo_ta NVARCHAR(500) NULL,
        hinh_anh_url NVARCHAR(300) NULL,
        trang_thai_ban NVARCHAR(20) NOT NULL,
        CONSTRAINT FK_BANH_DANH_MUC_BANH FOREIGN KEY (danh_muc_id) REFERENCES dbo.DANH_MUC_BANH(danh_muc_id),
        CONSTRAINT UQ_BANH_ten UNIQUE (ten_banh),
        CONSTRAINT CK_BANH_don_gia CHECK (don_gia_hien_hanh > 0),
        CONSTRAINT CK_BANH_trang_thai CHECK (trang_thai_ban IN (N'DANG_BAN', N'TAM_NGUNG', N'HET_HANG'))
    );

    IF OBJECT_ID(N'dbo.TON_BANH', N'U') IS NULL
    CREATE TABLE dbo.TON_BANH (
        banh_id INT NOT NULL CONSTRAINT PK_TON_BANH PRIMARY KEY,
        so_luong_hien_co INT NOT NULL,
        so_luong_dang_giu INT NOT NULL,
        updated_at DATETIME2 NOT NULL,
        CONSTRAINT FK_TON_BANH_BANH FOREIGN KEY (banh_id) REFERENCES dbo.BANH(banh_id),
        CONSTRAINT CK_TON_BANH_so_luong CHECK (so_luong_hien_co >= 0 AND so_luong_dang_giu >= 0 AND so_luong_dang_giu <= so_luong_hien_co)
    );

    IF OBJECT_ID(N'dbo.NHAT_KY_TON', N'U') IS NULL
    CREATE TABLE dbo.NHAT_KY_TON (
        nhat_ky_ton_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NHAT_KY_TON PRIMARY KEY,
        banh_id INT NOT NULL,
        loai_bien_dong NVARCHAR(30) NOT NULL,
        so_luong_thay_doi INT NOT NULL,
        ly_do NVARCHAR(255) NOT NULL,
        created_by_fk INT NULL,
        created_at DATETIME2 NOT NULL,
        CONSTRAINT FK_NHAT_KY_TON_BANH FOREIGN KEY (banh_id) REFERENCES dbo.BANH(banh_id),
        CONSTRAINT FK_NHAT_KY_TON_NHAN_VIEN FOREIGN KEY (created_by_fk) REFERENCES dbo.NHAN_VIEN(nhan_vien_id),
        CONSTRAINT CK_NHAT_KY_TON_loai CHECK (loai_bien_dong IN (N'NHAP_THEM', N'DIEU_CHINH', N'HOAN_GIU', N'CHOT_BAN'))
    );

    IF OBJECT_ID(N'dbo.GIO_HANG', N'U') IS NULL
    CREATE TABLE dbo.GIO_HANG (
        gio_hang_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GIO_HANG PRIMARY KEY,
        khach_hang_id INT NOT NULL,
        updated_at DATETIME2 NOT NULL,
        CONSTRAINT FK_GIO_HANG_KHACH_HANG FOREIGN KEY (khach_hang_id) REFERENCES dbo.KHACH_HANG(khach_hang_id),
        CONSTRAINT UQ_GIO_HANG_khach_hang UNIQUE (khach_hang_id)
    );

    IF OBJECT_ID(N'dbo.MUC_GIO_HANG', N'U') IS NULL
    CREATE TABLE dbo.MUC_GIO_HANG (
        gio_hang_id INT NOT NULL,
        banh_id INT NOT NULL,
        so_luong INT NOT NULL,
        don_gia_tam_tinh DECIMAL(14,2) NOT NULL,
        CONSTRAINT PK_MUC_GIO_HANG PRIMARY KEY (gio_hang_id, banh_id),
        CONSTRAINT FK_MUC_GIO_HANG_GIO_HANG FOREIGN KEY (gio_hang_id) REFERENCES dbo.GIO_HANG(gio_hang_id),
        CONSTRAINT FK_MUC_GIO_HANG_BANH FOREIGN KEY (banh_id) REFERENCES dbo.BANH(banh_id),
        CONSTRAINT CK_MUC_GIO_HANG_so_luong CHECK (so_luong > 0),
        CONSTRAINT CK_MUC_GIO_HANG_don_gia CHECK (don_gia_tam_tinh > 0)
    );

    IF OBJECT_ID(N'dbo.DON_HANG', N'U') IS NULL
    CREATE TABLE dbo.DON_HANG (
        don_hang_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DON_HANG PRIMARY KEY,
        ma_don NVARCHAR(30) NOT NULL,
        khach_hang_id INT NOT NULL,
        trang_thai_don NVARCHAR(20) NOT NULL,
        nguoi_nhan NVARCHAR(100) NOT NULL,
        so_dien_thoai_nhan NVARCHAR(15) NOT NULL,
        dia_chi_giao_snapshot NVARCHAR(300) NOT NULL,
        ghi_chu NVARCHAR(255) NULL,
        phi_giao_hang DECIMAL(14,2) NOT NULL,
        tong_cod DECIMAL(14,2) NOT NULL,
        created_at DATETIME2 NOT NULL,
        CONSTRAINT FK_DON_HANG_KHACH_HANG FOREIGN KEY (khach_hang_id) REFERENCES dbo.KHACH_HANG(khach_hang_id),
        CONSTRAINT UQ_DON_HANG_ma_don UNIQUE (ma_don),
        CONSTRAINT CK_DON_HANG_trang_thai CHECK (trang_thai_don IN (N'CHO_XAC_NHAN', N'DA_XAC_NHAN', N'DANG_LAM', N'DANG_GIAO', N'GIAO_THAT_BAI', N'HOAN_THANH', N'DA_HUY', N'TU_CHOI')),
        CONSTRAINT CK_DON_HANG_tien CHECK (phi_giao_hang >= 0 AND tong_cod >= phi_giao_hang)
    );

    IF OBJECT_ID(N'dbo.CHI_TIET_DON', N'U') IS NULL
    CREATE TABLE dbo.CHI_TIET_DON (
        don_hang_id INT NOT NULL,
        banh_id INT NOT NULL,
        ten_banh_dat NVARCHAR(150) NOT NULL,
        don_gia_dat DECIMAL(14,2) NOT NULL,
        so_luong_dat INT NOT NULL,
        thanh_tien DECIMAL(14,2) NOT NULL,
        CONSTRAINT PK_CHI_TIET_DON PRIMARY KEY (don_hang_id, banh_id),
        CONSTRAINT FK_CHI_TIET_DON_DON_HANG FOREIGN KEY (don_hang_id) REFERENCES dbo.DON_HANG(don_hang_id),
        CONSTRAINT FK_CHI_TIET_DON_BANH FOREIGN KEY (banh_id) REFERENCES dbo.BANH(banh_id),
        CONSTRAINT CK_CHI_TIET_DON_so_luong CHECK (so_luong_dat > 0),
        CONSTRAINT CK_CHI_TIET_DON_don_gia CHECK (don_gia_dat > 0),
        CONSTRAINT CK_CHI_TIET_DON_thanh_tien CHECK (thanh_tien = don_gia_dat * so_luong_dat)
    );

    IF OBJECT_ID(N'dbo.LICH_SU_DON', N'U') IS NULL
    CREATE TABLE dbo.LICH_SU_DON (
        lich_su_don_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LICH_SU_DON PRIMARY KEY,
        don_hang_id INT NOT NULL,
        trang_thai_tu NVARCHAR(20) NULL,
        trang_thai_den NVARCHAR(20) NOT NULL,
        thoi_diem_chuyen DATETIME2 NOT NULL,
        nguoi_thuc_hien_fk INT NULL,
        ghi_chu NVARCHAR(255) NULL,
        CONSTRAINT FK_LICH_SU_DON_DON_HANG FOREIGN KEY (don_hang_id) REFERENCES dbo.DON_HANG(don_hang_id),
        CONSTRAINT FK_LICH_SU_DON_TAI_KHOAN FOREIGN KEY (nguoi_thuc_hien_fk) REFERENCES dbo.TAI_KHOAN(tai_khoan_id),
        CONSTRAINT CK_LICH_SU_DON_trang_thai_tu CHECK (trang_thai_tu IS NULL OR trang_thai_tu IN (N'CHO_XAC_NHAN', N'DA_XAC_NHAN', N'DANG_LAM', N'DANG_GIAO', N'GIAO_THAT_BAI', N'HOAN_THANH', N'DA_HUY', N'TU_CHOI')),
        CONSTRAINT CK_LICH_SU_DON_trang_thai_den CHECK (trang_thai_den IN (N'CHO_XAC_NHAN', N'DA_XAC_NHAN', N'DANG_LAM', N'DANG_GIAO', N'GIAO_THAT_BAI', N'HOAN_THANH', N'DA_HUY', N'TU_CHOI'))
    );

    IF OBJECT_ID(N'dbo.LAN_GIAO', N'U') IS NULL
    CREATE TABLE dbo.LAN_GIAO (
        lan_giao_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LAN_GIAO PRIMARY KEY,
        don_hang_id INT NOT NULL,
        giao_hang_id INT NOT NULL,
        lan_thu INT NOT NULL,
        ket_qua_lan_giao NVARCHAR(20) NOT NULL,
        ly_do_that_bai NVARCHAR(255) NULL,
        thoi_diem_ban_giao DATETIME2 NOT NULL,
        thoi_diem_ket_qua DATETIME2 NULL,
        CONSTRAINT FK_LAN_GIAO_DON_HANG FOREIGN KEY (don_hang_id) REFERENCES dbo.DON_HANG(don_hang_id),
        CONSTRAINT FK_LAN_GIAO_NHAN_VIEN FOREIGN KEY (giao_hang_id) REFERENCES dbo.NHAN_VIEN(nhan_vien_id),
        CONSTRAINT UQ_LAN_GIAO_don_lan UNIQUE (don_hang_id, lan_thu),
        CONSTRAINT CK_LAN_GIAO_lan_thu CHECK (lan_thu > 0),
        CONSTRAINT CK_LAN_GIAO_ket_qua CHECK (ket_qua_lan_giao IN (N'DANG_GIAO', N'THANH_CONG', N'THAT_BAI')),
        CONSTRAINT CK_LAN_GIAO_ly_do CHECK (ket_qua_lan_giao <> N'THAT_BAI' OR (ly_do_that_bai IS NOT NULL AND LEN(LTRIM(RTRIM(ly_do_that_bai))) > 0)),
        CONSTRAINT CK_LAN_GIAO_thoi_diem CHECK (
            (ket_qua_lan_giao = N'DANG_GIAO' AND thoi_diem_ket_qua IS NULL)
            OR (ket_qua_lan_giao IN (N'THANH_CONG', N'THAT_BAI') AND thoi_diem_ket_qua IS NOT NULL AND thoi_diem_ket_qua >= thoi_diem_ban_giao))
    );

    IF OBJECT_ID(N'dbo.PHIEU_THU_COD', N'U') IS NULL
    CREATE TABLE dbo.PHIEU_THU_COD (
        phieu_thu_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PHIEU_THU_COD PRIMARY KEY,
        lan_giao_id INT NOT NULL,
        so_tien_thu DECIMAL(14,2) NOT NULL,
        thoi_diem_thu DATETIME2 NOT NULL,
        nguoi_giao_xac_nhan INT NOT NULL,
        CONSTRAINT FK_PHIEU_THU_COD_LAN_GIAO FOREIGN KEY (lan_giao_id) REFERENCES dbo.LAN_GIAO(lan_giao_id),
        CONSTRAINT FK_PHIEU_THU_COD_NHAN_VIEN FOREIGN KEY (nguoi_giao_xac_nhan) REFERENCES dbo.NHAN_VIEN(nhan_vien_id),
        CONSTRAINT UQ_PHIEU_THU_COD_lan_giao UNIQUE (lan_giao_id),
        CONSTRAINT CK_PHIEU_THU_COD_so_tien CHECK (so_tien_thu >= 0)
    );

    IF OBJECT_ID(N'dbo.DOI_SOAT_COD', N'U') IS NULL
    CREATE TABLE dbo.DOI_SOAT_COD (
        doi_soat_id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DOI_SOAT_COD PRIMARY KEY,
        phieu_thu_id INT NOT NULL,
        so_tien_ban_giao DECIMAL(14,2) NOT NULL,
        ket_qua_doi_soat NVARCHAR(20) NOT NULL,
        huong_xu_ly NVARCHAR(255) NULL,
        thoi_diem_doi_soat DATETIME2 NOT NULL,
        nguoi_doi_soat_id INT NOT NULL,
        CONSTRAINT FK_DOI_SOAT_COD_PHIEU_THU_COD FOREIGN KEY (phieu_thu_id) REFERENCES dbo.PHIEU_THU_COD(phieu_thu_id),
        CONSTRAINT FK_DOI_SOAT_COD_NHAN_VIEN FOREIGN KEY (nguoi_doi_soat_id) REFERENCES dbo.NHAN_VIEN(nhan_vien_id),
        CONSTRAINT UQ_DOI_SOAT_COD_phieu_thu UNIQUE (phieu_thu_id),
        CONSTRAINT CK_DOI_SOAT_COD_so_tien CHECK (so_tien_ban_giao >= 0),
        CONSTRAINT CK_DOI_SOAT_COD_ket_qua CHECK (ket_qua_doi_soat IN (N'DU_TIEN', N'THIEU_TIEN', N'THUA_TIEN', N'DANG_XU_LY'))
    );

    COMMIT TRANSACTION;
    PRINT N'Schema ready. Run 02_VerifySchema.sql to check existing definitions.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
