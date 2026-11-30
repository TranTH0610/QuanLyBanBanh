using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Kho lịch sử dùng chung, đọc/ghi đúng bảy cột LICH_SU_DON.</summary>
public sealed class KhoLichSuDon : IKhoLichSuDon
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối đọc và giao dịch ghi dùng chung.</summary>
    public KhoLichSuDon(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Đọc theo thời gian và định danh để thứ tự ổn định khi trùng thời điểm.</summary>
    public List<LichSuDon> LayTheoDon(int maDonHang)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT lich_su_don_id, don_hang_id, trang_thai_tu, trang_thai_den,
                thoi_diem_chuyen, nguoi_thuc_hien_fk, ghi_chu
            FROM dbo.LICH_SU_DON WHERE don_hang_id = @don ORDER BY thoi_diem_chuyen, lich_su_don_id;
            """, ketNoi);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<LichSuDon> cacLichSu = new();
        while (dong.Read())
        {
            cacLichSu.Add(new LichSuDon(this)
            {
                MaLichSuDon = dong.GetInt32(0),
                MaDonHang = dong.GetInt32(1),
                TrangThaiTu = dong.IsDBNull(2) ? null : dong.GetString(2),
                TrangThaiDen = dong.GetString(3),
                ThoiDiemChuyen = dong.GetDateTime(4),
                MaNguoiThucHien = dong.IsDBNull(5) ? null : dong.GetInt32(5),
                GhiChu = dong.IsDBNull(6) ? null : dong.GetString(6)
            });
        }

        return cacLichSu;
    }

    /// <summary>Ghi lịch sử cùng giao dịch đổi trạng thái/hoàn tồn, không tự mở giao dịch khác.</summary>
    public void GhiChuyenTrangThai(LichSuDon lichSu)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT INTO dbo.LICH_SU_DON (don_hang_id, trang_thai_tu, trang_thai_den,
                thoi_diem_chuyen, nguoi_thuc_hien_fk, ghi_chu)
            VALUES (@don, @tu, @den, @luc, @nguoi, @ghi_chu);
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = lichSu.MaDonHang;
        lenh.Parameters.Add("@tu", SqlDbType.NVarChar, 20).Value = (object?)lichSu.TrangThaiTu ?? DBNull.Value;
        lenh.Parameters.Add("@den", SqlDbType.NVarChar, 20).Value = lichSu.TrangThaiDen;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = lichSu.ThoiDiemChuyen;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = (object?)lichSu.MaNguoiThucHien ?? DBNull.Value;
        lenh.Parameters.Add("@ghi_chu", SqlDbType.NVarChar, 255).Value = (object?)lichSu.GhiChu ?? DBNull.Value;
        lenh.ExecuteNonQuery();
    }
}
