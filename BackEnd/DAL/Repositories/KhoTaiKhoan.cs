using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc tài khoản từ đúng bảng TAI_KHOAN của schema đã chốt.</summary>
public sealed class KhoTaiKhoan : IKhoTaiKhoan
{
    /// <summary>Đọc theo mã bằng cùng transaction khi đang sửa hồ sơ/tài khoản.</summary>
    public TaiKhoan? TimTheoMa(int maTaiKhoan)
    {
        string khoa = _giaoDich.DangThucHien ? " WITH (UPDLOCK,HOLDLOCK)" : "";
        string sql = "SELECT tai_khoan_id,ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at FROM dbo.TAI_KHOAN"
            + khoa + " WHERE tai_khoan_id=@ma;";
        using SqlConnection? ketNoi = _giaoDich.DangThucHien ? null : _boTaoKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = _giaoDich.DangThucHien ? _giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maTaiKhoan;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return new TaiKhoan(this, _boKiemTraMatKhau)
        {
            MaTaiKhoan = dong.GetInt32(0),
            TenDangNhap = dong.GetString(1),
            MatKhauBam = dong.GetString(2),
            VaiTro = dong.GetString(3),
            TrangThai = dong.GetString(4),
            ThoiDiemTao = DateTime.SpecifyKind(dong.GetDateTime(5), DateTimeKind.Utc)
        };
    }

    /// <summary>Đổi khả năng truy cập và đồng bộ hồ sơ nhân viên hoặc khách trong cùng giao dịch.</summary>
    public bool DoiTrangThai(int maTaiKhoan, string trangThaiMoi)
    {
        using SqlCommand lenh = _giaoDich.TaoLenhGhi("""
            UPDATE dbo.TAI_KHOAN SET trang_thai=@trang_thai WHERE tai_khoan_id=@ma;
            DECLARE @da_sua INT=@@ROWCOUNT;
            UPDATE dbo.NHAN_VIEN SET trang_thai=CASE WHEN @trang_thai=N'ACTIVE' THEN N'ACTIVE' ELSE N'INACTIVE' END
            WHERE tai_khoan_id=@ma AND loai_nhan_vien IN (N'CUA_HANG',N'GIAO_HANG');
            UPDATE k SET trang_thai=CASE WHEN @trang_thai=N'ACTIVE' THEN N'NORMAL' ELSE N'BLOCKED' END
            FROM dbo.KHACH_HANG k JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
            WHERE k.tai_khoan_id=@ma AND a.vai_tro=N'KHACH_HANG';
            SELECT @da_sua;
            """);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maTaiKhoan;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThaiMoi;
        return (int)lenh.ExecuteScalar()! == 1;
    }

    /// <summary>Chỉ chuyển giữa hai vai trò làm việc, không cấp Admin qua UC-11.</summary>
    public bool DoiVaiTro(int maTaiKhoan, string vaiTroMoi)
    {
        using SqlCommand lenh = _giaoDich.TaoLenhGhi("""
            UPDATE dbo.TAI_KHOAN SET vai_tro=@vai_tro
            WHERE tai_khoan_id=@ma AND vai_tro IN (N'NHAN_VIEN',N'GIAO_HANG');
            """);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maTaiKhoan;
        lenh.Parameters.Add("@vai_tro", SqlDbType.NVarChar, 20).Value = vaiTroMoi;
        return lenh.ExecuteNonQuery() == 1;
    }

    private readonly SqlConnectionFactory _boTaoKetNoi;
    private readonly IKiemTraMatKhau _boKiemTraMatKhau;
    private readonly GiaoDichDuLieu _giaoDich;

    /// <summary>Nhận bộ tạo kết nối dùng chung; không giữ kết nối mở giữa các yêu cầu.</summary>
    public KhoTaiKhoan(
        SqlConnectionFactory boTaoKetNoi,
        IKiemTraMatKhau boKiemTraMatKhau,
        GiaoDichDuLieu giaoDich)
    {
        _boTaoKetNoi = boTaoKetNoi;
        _boKiemTraMatKhau = boKiemTraMatKhau;
        _giaoDich = giaoDich;
    }

    /// <summary>Kiểm tra trùng tên tại SQL Server, bao gồm quy tắc hoa/thường của database.</summary>
    public bool KiemTraTrungTen(string tenDangNhap)
    {
        using SqlConnection ketNoi = _boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(
            "SELECT COUNT(*) FROM dbo.TAI_KHOAN WHERE ten_dang_nhap = @ten;", ketNoi);
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 50).Value = tenDangNhap;
        return (int)lenh.ExecuteScalar()! > 0;
    }

    /// <summary>Lưu tài khoản ACTIVE và thời điểm UTC trong giao dịch hiện tại.</summary>
    public TaiKhoan TaoTaiKhoan(string tenDangNhap, string matKhauBam, string vaiTro)
    {
        const string cauLenh = """
            INSERT INTO dbo.TAI_KHOAN (ten_dang_nhap, mat_khau_bam, vai_tro, trang_thai, created_at)
            OUTPUT INSERTED.tai_khoan_id
            VALUES (@ten, @bam, @vai_tro, N'ACTIVE', @thoi_diem);
            """;
        DateTime thoiDiemTao = DateTime.UtcNow;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 50).Value = tenDangNhap;
        lenh.Parameters.Add("@bam", SqlDbType.NVarChar, 255).Value = matKhauBam;
        lenh.Parameters.Add("@vai_tro", SqlDbType.NVarChar, 20).Value = vaiTro;
        lenh.Parameters.Add("@thoi_diem", SqlDbType.DateTime2).Value = thoiDiemTao;
        int maTaiKhoan = (int)lenh.ExecuteScalar()!;

        return new TaiKhoan(this, _boKiemTraMatKhau)
        {
            MaTaiKhoan = maTaiKhoan,
            TenDangNhap = tenDangNhap,
            MatKhauBam = matKhauBam,
            VaiTro = vaiTro,
            TrangThai = "ACTIVE",
            ThoiDiemTao = thoiDiemTao
        };
    }

    /// <summary>Tra cứu tên bằng tham số SQL; trả về đầy đủ sáu thuộc tính của tài khoản.</summary>
    public TaiKhoan? TimTheoTen(string tenDangNhap)
    {
        using SqlConnection ketNoi = _boTaoKetNoi.CreateConnection();
        ketNoi.Open();

        const string cauTruyVan = """
            SELECT tai_khoan_id, ten_dang_nhap, mat_khau_bam, vai_tro, trang_thai, created_at
            FROM dbo.TAI_KHOAN
            WHERE ten_dang_nhap = @ten_dang_nhap;
            """;

        using SqlCommand lenh = new(cauTruyVan, ketNoi);
        lenh.Parameters.Add("@ten_dang_nhap", SqlDbType.NVarChar, 50).Value = tenDangNhap;

        using SqlDataReader duLieu = lenh.ExecuteReader();
        if (!duLieu.Read())
        {
            return null;
        }

        return new TaiKhoan(this, _boKiemTraMatKhau)
        {
            MaTaiKhoan = duLieu.GetInt32(0),
            TenDangNhap = duLieu.GetString(1),
            MatKhauBam = duLieu.GetString(2),
            VaiTro = duLieu.GetString(3),
            TrangThai = duLieu.GetString(4),
            ThoiDiemTao = duLieu.GetDateTime(5)
        };
    }
}
