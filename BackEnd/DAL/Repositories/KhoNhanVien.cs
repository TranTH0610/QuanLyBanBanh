using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc/ghi NHAN_VIEN, không sao chép dữ liệu theo từng UC.</summary>
public sealed class KhoNhanVien : IKhoNhanVien
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối và giao dịch dùng chung với tài khoản/nhật ký.</summary>
    public KhoNhanVien(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Đọc nhân viên cửa hàng/người giao; không đưa hồ sơ Admin vào quản lý UC-11.</summary>
    public List<NhanVien> LayDanhSach(string trangThai)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT nhan_vien_id,tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai
            FROM dbo.NHAN_VIEN WHERE loai_nhan_vien IN (N'CUA_HANG',N'GIAO_HANG')
                AND (@trang_thai=N'' OR trang_thai=@trang_thai)
            ORDER BY ho_ten,nhan_vien_id;
            """, ketNoi);
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<NhanVien> danhSach = new();
        while (dong.Read())
        {
            danhSach.Add(DocHoSo(dong));
        }

        return danhSach;
    }

    /// <summary>Tạo hồ sơ đúng loại với tài khoản tương ứng; lỗi UNIQUE sẽ rollback cả tạo tài khoản.</summary>
    public int TaoHoSo(NhanVien nhanVien)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
            OUTPUT INSERTED.nhan_vien_id
            SELECT @tai_khoan,@ho_ten,@loai,@dien_thoai,N'ACTIVE'
            WHERE EXISTS (SELECT 1 FROM dbo.TAI_KHOAN WHERE tai_khoan_id=@tai_khoan
                AND vai_tro=CASE WHEN @loai=N'CUA_HANG' THEN N'NHAN_VIEN' ELSE N'GIAO_HANG' END
                AND trang_thai=N'ACTIVE');
            """);
        ThemThongTin(lenh, nhanVien);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = nhanVien.MaTaiKhoan;
        return lenh.ExecuteScalar() is int ma ? ma : 0;
    }

    /// <summary>Đọc hồ sơ; khóa khi đang sửa để hai thao tác UC-11 không chồng nhau.</summary>
    public NhanVien? TimTheoMa(int maNhanVien)
    {
        string khoa = giaoDich.DangThucHien ? " WITH (UPDLOCK,HOLDLOCK)" : "";
        string sql = "SELECT nhan_vien_id,tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai FROM dbo.NHAN_VIEN"
            + khoa + " WHERE nhan_vien_id=@ma;";
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maNhanVien;
        using SqlDataReader dong = lenh.ExecuteReader();
        return dong.Read() ? DocHoSo(dong) : null;
    }

    /// <summary>Cập nhật ba trường hồ sơ; giữ định danh và mọi liên kết lịch sử.</summary>
    public bool CapNhatHoSo(NhanVien nhanVien)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE dbo.NHAN_VIEN SET ho_ten=@ho_ten,loai_nhan_vien=@loai,so_dien_thoai=@dien_thoai
            WHERE nhan_vien_id=@ma AND loai_nhan_vien IN (N'CUA_HANG',N'GIAO_HANG');
            """);
        ThemThongTin(lenh, nhanVien);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = nhanVien.MaNhanVien;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>Giữ khóa kết quả kiểm tra trong giao dịch; không xử lý phân công thay UC-13.</summary>
    public bool CoPhanCongDangGiao(int maNhanVien)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            SELECT COUNT(*) FROM dbo.LAN_GIAO WITH (UPDLOCK,HOLDLOCK)
            WHERE giao_hang_id=@nguoi AND ket_qua_lan_giao=N'DANG_GIAO';
            """);
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNhanVien;
        return (int)lenh.ExecuteScalar()! > 0;
    }

    /// <summary>Ánh xạ đúng sáu thuộc tính của lớp.</summary>
    private NhanVien DocHoSo(SqlDataReader dong)
    {
        return new NhanVien(this)
        {
            MaNhanVien = dong.GetInt32(0),
            MaTaiKhoan = dong.GetInt32(1),
            HoTen = dong.GetString(2),
            LoaiNhanVien = dong.GetString(3),
            SoDienThoai = dong.GetString(4),
            TrangThai = dong.GetString(5)
        };
    }

    /// <summary>Gắn tham số chung cho tạo và cập nhật hồ sơ.</summary>
    private static void ThemThongTin(SqlCommand lenh, NhanVien nhanVien)
    {
        lenh.Parameters.Add("@ho_ten", SqlDbType.NVarChar, 100).Value = nhanVien.HoTen;
        lenh.Parameters.Add("@loai", SqlDbType.NVarChar, 20).Value = nhanVien.LoaiNhanVien;
        lenh.Parameters.Add("@dien_thoai", SqlDbType.NVarChar, 15).Value = nhanVien.SoDienThoai;
    }
}
