using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc danh mục theo schema hiện có, không thêm dữ liệu mẫu.</summary>
public sealed class KhoDanhMucBanh : IKhoDanhMucBanh
{
    private readonly SqlConnectionFactory boTaoKetNoi;

    /// <summary>Nhận bộ tạo kết nối dùng chung.</summary>
    public KhoDanhMucBanh(SqlConnectionFactory boKetNoi)
    {
        boTaoKetNoi = boKetNoi;
    }

    /// <summary>Tìm danh mục bằng khóa chính; BLL kiểm tra trạng thái sử dụng.</summary>
    public DanhMucBanh? TimTheoMa(int maDanhMuc)
    {
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT danh_muc_id, ten_danh_muc, mo_ta, trang_thai
            FROM dbo.DANH_MUC_BANH WHERE danh_muc_id = @ma;
            """, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maDanhMuc;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return DocDanhMuc(dong);
    }

    /// <summary>Lấy danh mục hoạt động một lần cho toàn bộ danh sách bánh.</summary>
    public List<DanhMucBanh> LayDangHoatDong()
    {
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT danh_muc_id, ten_danh_muc, mo_ta, trang_thai
            FROM dbo.DANH_MUC_BANH WHERE trang_thai = N'ACTIVE' ORDER BY danh_muc_id;
            """, ketNoi);
        using SqlDataReader dong = lenh.ExecuteReader();
        List<DanhMucBanh> cacDanhMuc = [];
        while (dong.Read())
        {
            cacDanhMuc.Add(DocDanhMuc(dong));
        }

        return cacDanhMuc;
    }

    /// <summary>Ánh xạ bốn thuộc tính của danh mục từ cùng một cấu trúc hàng.</summary>
    private DanhMucBanh DocDanhMuc(SqlDataReader dong)
    {
        return new DanhMucBanh(this)
        {
            MaDanhMuc = dong.GetInt32(0),
            TenDanhMuc = dong.GetString(1),
            MoTa = dong.IsDBNull(2) ? null : dong.GetString(2),
            TrangThai = dong.GetString(3)
        };
    }
}
