using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Nhật ký quản trị theo schema hiện có, dùng cùng transaction của thao tác Admin.</summary>
public sealed class KhoNhatKyQuanTri : IKhoNhatKyQuanTri
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối và giao dịch theo request.</summary>
    public KhoNhatKyQuanTri(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Ghi bản trước/sau; created_at do DEFAULT database sinh đúng schema.</summary>
    public void GhiNhatKy(NhatKyQuanTri nhatKy)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT dbo.NHAT_KY_QUAN_TRI(tai_khoan_admin_id,hanh_dong,doi_tuong,doi_tuong_id,noi_dung_thay_doi)
            SELECT @tai_khoan,@hanh_dong,@doi_tuong,@ma,@noi_dung
            WHERE EXISTS (SELECT 1 FROM dbo.TAI_KHOAN WHERE tai_khoan_id=@tai_khoan AND vai_tro=N'ADMIN' AND trang_thai=N'ACTIVE');
            """);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = nhatKy.MaTaiKhoanAdmin;
        lenh.Parameters.Add("@hanh_dong", SqlDbType.NVarChar, 60).Value = nhatKy.HanhDong;
        lenh.Parameters.Add("@doi_tuong", SqlDbType.NVarChar, 50).Value = nhatKy.DoiTuong;
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = (object?)nhatKy.MaDoiTuong ?? DBNull.Value;
        lenh.Parameters.Add("@noi_dung", SqlDbType.NVarChar, -1).Value = (object?)nhatKy.NoiDungThayDoi ?? DBNull.Value;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Không ghi được nhật ký. Toàn bộ cập nhật đã được hoàn tác.");
        }
    }

    /// <summary>Chỉ đọc các bản kiểm tra của đúng khoản COD, không trả toàn bộ nhật ký quản trị.</summary>
    public List<NhatKyQuanTri> LayLichSuDoiSoat(int maDoiSoat)
    {
        const string sql = """
            SELECT nhat_ky_id,tai_khoan_admin_id,hanh_dong,doi_tuong,doi_tuong_id,noi_dung_thay_doi,created_at
            FROM dbo.NHAT_KY_QUAN_TRI WHERE doi_tuong=N'DOI_SOAT_COD' AND hanh_dong=N'KIEM_TRA_COD'
                AND doi_tuong_id=@ma ORDER BY created_at,nhat_ky_id;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maDoiSoat;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<NhatKyQuanTri> lichSu = new();
        while (dong.Read())
        {
            lichSu.Add(new NhatKyQuanTri(this)
            {
                MaNhatKy = dong.GetInt64(0),
                MaTaiKhoanAdmin = dong.GetInt32(1),
                HanhDong = dong.GetString(2),
                DoiTuong = dong.GetString(3),
                MaDoiTuong = dong.IsDBNull(4) ? null : dong.GetInt32(4),
                NoiDungThayDoi = dong.IsDBNull(5) ? null : dong.GetString(5),
                ThoiDiemTao = DateTime.SpecifyKind(dong.GetDateTime(6), DateTimeKind.Utc)
            });
        }

        return lichSu;
    }
}
