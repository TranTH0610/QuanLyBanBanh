using System.Data;
using LoViSong.Domain;

namespace LoViSong.DAL.Repositories;

/// <summary>Ghi biến động tồn cùng transaction, không mở giao dịch riêng.</summary>
public sealed class KhoNhatKyTon : IKhoNhatKyTon
{
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận giao dịch dùng chung với đơn và tồn.</summary>
    public KhoNhatKyTon(GiaoDichDuLieu giaoDichDuLieu)
    {
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Lưu đúng bảy cột, giữ dấu tăng/giảm và nhân viên kiểm kê.</summary>
    public void GhiBienDong(NhatKyTon nhatKy)
    {
        using var lenh = giaoDich.TaoLenhGhi("""
            INSERT dbo.NHAT_KY_TON(banh_id,loai_bien_dong,so_luong_thay_doi,ly_do,created_by_fk,created_at)
            VALUES(@banh,@loai,@luong,@ly_do,@nguoi,@luc);
            """);
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = nhatKy.MaBanh;
        lenh.Parameters.Add("@loai", SqlDbType.NVarChar, 30).Value = nhatKy.LoaiBienDong;
        lenh.Parameters.Add("@luong", SqlDbType.Int).Value = nhatKy.SoLuongThayDoi;
        lenh.Parameters.Add("@ly_do", SqlDbType.NVarChar, 255).Value = nhatKy.LyDo;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = (object?)nhatKy.MaNhanVienThucHien ?? DBNull.Value;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = nhatKy.ThoiDiemTao;
        lenh.ExecuteNonQuery();
    }
}
