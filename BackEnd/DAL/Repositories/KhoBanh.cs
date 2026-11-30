using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc/tìm bánh dùng chung UC-04 và UC-05, không ghi dữ liệu.</summary>
public sealed class KhoBanh : IKhoBanh
{
    private readonly SqlConnectionFactory boTaoKetNoi;

    /// <summary>Nhận bộ tạo kết nối dùng chung.</summary>
    public KhoBanh(SqlConnectionFactory boKetNoi)
    {
        boTaoKetNoi = boKetNoi;
    }

    /// <summary>Đọc cả DANG_BAN và HET_HANG trong danh mục ACTIVE; giữ thứ tự ổn định theo mã.</summary>
    public List<Banh> LayDangBan()
    {
        return TimKiem(string.Empty, null);
    }

    /// <summary>Dùng tham số SQL và CHARINDEX để %, _ hoặc [ được tìm như ký tự thường.</summary>
    public List<Banh> TimKiem(string tuKhoa, int? maDanhMuc)
    {
        // So khớp Unicode không phân biệt hoa/thường, vẫn phân biệt dấu tiếng Việt.
        const string cauLenh = """
            SELECT b.banh_id, b.danh_muc_id, b.ten_banh, b.don_gia_hien_hanh,
                b.mo_ta, b.hinh_anh_url, b.trang_thai_ban
            FROM dbo.BANH b JOIN dbo.DANH_MUC_BANH d ON d.danh_muc_id = b.danh_muc_id
            WHERE b.trang_thai_ban IN (N'DANG_BAN', N'HET_HANG') AND d.trang_thai = N'ACTIVE'
                AND (@danh_muc IS NULL OR b.danh_muc_id = @danh_muc)
                AND (@tu_khoa = N'' OR CHARINDEX(@tu_khoa, b.ten_banh COLLATE Latin1_General_100_CI_AS) > 0)
            ORDER BY b.banh_id;
            """;
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@tu_khoa", SqlDbType.NVarChar, 150).Value = tuKhoa;
        lenh.Parameters.Add("@danh_muc", SqlDbType.Int).Value = (object?)maDanhMuc ?? DBNull.Value;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<Banh> cacBanh = [];
        while (dong.Read())
        {
            cacBanh.Add(DocBanh(dong));
        }

        return cacBanh;
    }

    /// <summary>Tìm bánh bằng tham số SQL; không tự loại bánh tạm ngừng để các UC quản lý dùng lại.</summary>
    public Banh? TimTheoMa(int maBanh)
    {
        const string cauLenh = """
            SELECT banh_id, danh_muc_id, ten_banh, don_gia_hien_hanh, mo_ta, hinh_anh_url, trang_thai_ban
            FROM dbo.BANH WHERE banh_id = @ma;
            """;
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maBanh;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return DocBanh(dong);
    }

    /// <summary>Ánh xạ cùng một cấu trúc hàng cho cả truy vấn danh sách và chi tiết.</summary>
    private Banh DocBanh(SqlDataReader dong)
    {
        return new Banh(this)
        {
            MaBanh = dong.GetInt32(0),
            MaDanhMuc = dong.GetInt32(1),
            TenBanh = dong.GetString(2),
            DonGiaHienHanh = dong.GetDecimal(3),
            MoTa = dong.IsDBNull(4) ? null : dong.GetString(4),
            DuongDanHinhAnh = dong.IsDBNull(5) ? null : dong.GetString(5),
            TrangThaiBan = dong.GetString(6)
        };
    }
}
