using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc và tạo hồ sơ theo đúng bảng KHACH_HANG đã chốt.</summary>
public sealed class KhoKhachHang : IKhoKhachHang
{
    private readonly SqlConnectionFactory _boTaoKetNoi;
    private readonly GiaoDichDuLieu _giaoDich;

    /// <summary>Nhận kết nối đọc và giao dịch ghi dùng chung của yêu cầu.</summary>
    public KhoKhachHang(SqlConnectionFactory boTaoKetNoi, GiaoDichDuLieu giaoDich)
    {
        _boTaoKetNoi = boTaoKetNoi;
        _giaoDich = giaoDich;
    }

    /// <summary>UC-14: tìm cả hồ sơ NORMAL/BLOCKED; dùng kết nối và khóa hiện tại khi Admin thay trạng thái.</summary>
    public List<KhachHang> TimKiem(string tuKhoa)
    {
        string khoa = _giaoDich.DangThucHien ? " WITH (UPDLOCK,HOLDLOCK)" : "";
        string sql = """
            SELECT k.khach_hang_id,k.tai_khoan_id,k.ho_ten,k.so_dien_thoai,k.email,k.trang_thai
            FROM dbo.KHACH_HANG k
            """ + khoa + " " + """
            WHERE @tu=N'' OR @tu=CONVERT(NVARCHAR(20),k.khach_hang_id)
                OR @tu=CONCAT(N'KH',k.khach_hang_id)
                OR CHARINDEX(@tu,k.ho_ten)>0 OR CHARINDEX(@tu,k.so_dien_thoai)>0
            ORDER BY k.ho_ten,k.khach_hang_id;
            """;
        using SqlConnection? ketNoi = _giaoDich.DangThucHien ? null : _boTaoKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = _giaoDich.DangThucHien ? _giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@tu", SqlDbType.NVarChar, 150).Value = tuKhoa;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<KhachHang> ketQua = new();
        while (dong.Read())
        {
            ketQua.Add(new KhachHang(this)
            {
                MaKhachHang = dong.GetInt32(0),
                MaTaiKhoan = dong.GetInt32(1),
                HoTen = dong.GetString(2),
                SoDienThoai = dong.GetString(3),
                Email = dong.IsDBNull(4) ? null : dong.GetString(4),
                TrangThai = dong.GetString(5)
            });
        }

        return ketQua;
    }

    /// <summary>Kiểm tra liên hệ; email không nhập không được xem là trùng nhau.</summary>
    public bool KiemTraTrungLienHe(string? email, string soDienThoai)
    {
        const string cauLenh = """
            SELECT COUNT(*) FROM dbo.KHACH_HANG
            WHERE so_dien_thoai = @dien_thoai OR (@email IS NOT NULL AND email = @email);
            """;
        using SqlConnection ketNoi = _boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@dien_thoai", SqlDbType.NVarChar, 15).Value = soDienThoai;
        lenh.Parameters.Add("@email", SqlDbType.NVarChar, 254).Value = (object?)email ?? DBNull.Value;
        return (int)lenh.ExecuteScalar()! > 0;
    }

    /// <summary>Đọc đúng hồ sơ gắn tài khoản ACTIVE và vai trò khách hàng; không nhận ID khách từ trình duyệt.</summary>
    public KhachHang? TimTheoTaiKhoan(int maTaiKhoan)
    {
        const string cauLenh = """
            SELECT k.khach_hang_id, k.tai_khoan_id, k.ho_ten, k.so_dien_thoai, k.email, k.trang_thai
            FROM dbo.KHACH_HANG k
            JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
            WHERE k.tai_khoan_id = @tai_khoan AND t.trang_thai = N'ACTIVE' AND t.vai_tro = N'KHACH_HANG';
            """;
        using SqlConnection ketNoi = _boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return new KhachHang(this)
        {
            MaKhachHang = dong.GetInt32(0),
            MaTaiKhoan = dong.GetInt32(1),
            HoTen = dong.GetString(2),
            SoDienThoai = dong.GetString(3),
            Email = dong.IsDBNull(4) ? null : dong.GetString(4),
            TrangThai = dong.GetString(5)
        };
    }

    /// <summary>Chỉ sửa liên hệ; UNIQUE ngăn trùng và không tác động thông tin snapshot trong đơn cũ.</summary>
    public void CapNhatLienHe(int maKhachHang, string hoTen, string soDienThoai, string? email)
    {
        const string cauLenh = """
            UPDATE k SET ho_ten = @ho_ten, so_dien_thoai = @dien_thoai, email = @email
            FROM dbo.KHACH_HANG k
            JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
            WHERE k.khach_hang_id = @khach AND k.trang_thai = N'NORMAL'
                AND t.trang_thai = N'ACTIVE' AND t.vai_tro = N'KHACH_HANG';
            """;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        lenh.Parameters.Add("@ho_ten", SqlDbType.NVarChar, 100).Value = hoTen;
        lenh.Parameters.Add("@dien_thoai", SqlDbType.NVarChar, 15).Value = soDienThoai;
        lenh.Parameters.Add("@email", SqlDbType.NVarChar, 254).Value = (object?)email ?? DBNull.Value;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Hồ sơ không còn hoạt động. Vui lòng tải lại trang.");
        }
    }

    /// <summary>Tạo hồ sơ NORMAL trong cùng giao dịch đã tạo tài khoản.</summary>
    public KhachHang TaoHoSo(int maTaiKhoan, string hoTen, string soDienThoai, string? email)
    {
        const string cauLenh = """
            INSERT INTO dbo.KHACH_HANG (tai_khoan_id, ho_ten, so_dien_thoai, email, trang_thai)
            OUTPUT INSERTED.khach_hang_id
            VALUES (@tai_khoan, @ho_ten, @dien_thoai, @email, N'NORMAL');
            """;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        lenh.Parameters.Add("@ho_ten", SqlDbType.NVarChar, 100).Value = hoTen;
        lenh.Parameters.Add("@dien_thoai", SqlDbType.NVarChar, 15).Value = soDienThoai;
        lenh.Parameters.Add("@email", SqlDbType.NVarChar, 254).Value = (object?)email ?? DBNull.Value;
        int maKhachHang = (int)lenh.ExecuteScalar()!;

        return new KhachHang(this)
        {
            MaKhachHang = maKhachHang,
            MaTaiKhoan = maTaiKhoan,
            HoTen = hoTen,
            SoDienThoai = soDienThoai,
            Email = email,
            TrangThai = "NORMAL"
        };
    }
}
