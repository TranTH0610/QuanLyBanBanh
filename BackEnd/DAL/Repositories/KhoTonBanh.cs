using System.Data;
using System.Text.Json;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc số lượng tồn; không giữ, hoàn hoặc chốt bánh trong UC-04.</summary>
public sealed class KhoTonBanh : IKhoTonBanh
{
    private readonly SqlConnectionFactory boTaoKetNoi;

    /// <summary>Nhận bộ tạo kết nối dùng chung.</summary>
    public KhoTonBanh(SqlConnectionFactory boKetNoi)
    {
        boTaoKetNoi = boKetNoi;
    }

    /// <summary>Truyền danh sách mã bằng một tham số JSON, tránh gọi SQL riêng cho từng bánh.</summary>
    public Dictionary<int, TonBanh> LayTheoCacBanh(List<int> cacMaBanh)
    {
        Dictionary<int, TonBanh> ketQua = [];
        if (cacMaBanh.Count == 0)
        {
            return ketQua;
        }

        const string cauLenh = """
            SELECT banh_id, so_luong_hien_co, so_luong_dang_giu, updated_at
            FROM dbo.TON_BANH
            WHERE banh_id IN (SELECT ma_banh FROM OPENJSON(@cac_ma) WITH (ma_banh INT '$'));
            """;
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@cac_ma", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(cacMaBanh);
        using SqlDataReader dong = lenh.ExecuteReader();
        while (dong.Read())
        {
            TonBanh tonBanh = new()
            {
                MaBanh = dong.GetInt32(0),
                SoLuongHienCo = dong.GetInt32(1),
                SoLuongDangGiu = dong.GetInt32(2),
                ThoiDiemCapNhat = dong.GetDateTime(3)
            };
            ketQua.Add(tonBanh.MaBanh, tonBanh);
        }

        return ketQua;
    }
}
