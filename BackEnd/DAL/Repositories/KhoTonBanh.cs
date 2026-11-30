using System.Data;
using System.Text.Json;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc tồn dùng chung; chỉ UC-06 ghi giữ lượng trong transaction, không giảm tồn vật lý.</summary>
public sealed class KhoTonBanh : IKhoTonBanh
{
    private readonly SqlConnectionFactory boTaoKetNoi;
    private readonly GiaoDichDuLieu? giaoDich;

    /// <summary>Nhận bộ tạo kết nối dùng chung.</summary>
    public KhoTonBanh(SqlConnectionFactory boKetNoi, GiaoDichDuLieu? giaoDichDuLieu = null)
    {
        boTaoKetNoi = boKetNoi;
        giaoDich = giaoDichDuLieu;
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
            TonBanh tonBanh = new(this)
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

    /// <summary>Giữ tồn bằng điều kiện tại lúc ghi, không giảm tồn vật lý; cấm ghi ngoài transaction.</summary>
    public bool GiuSoLuong(int maBanh, int soLuong)
    {
        if (giaoDich is null)
        {
            throw new InvalidOperationException("Giữ tồn cần giao dịch đặt đơn.");
        }

        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE t SET so_luong_dang_giu = so_luong_dang_giu + @luong, updated_at = SYSUTCDATETIME()
            FROM dbo.TON_BANH t
            WHERE t.banh_id = @banh AND @luong > 0
                AND @luong <= t.so_luong_hien_co - t.so_luong_dang_giu
                AND EXISTS (SELECT 1 FROM dbo.BANH b JOIN dbo.DANH_MUC_BANH d ON d.danh_muc_id = b.danh_muc_id
                    WHERE b.banh_id = t.banh_id AND b.trang_thai_ban = N'DANG_BAN' AND d.trang_thai = N'ACTIVE');
            """);
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        lenh.Parameters.Add("@luong", SqlDbType.Int).Value = soLuong;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>Chỉ giảm lượng giữ; cập nhật có điều kiện để không âm và không hoàn một phần.</summary>
    public void HoanSoLuong(int maBanh, int soLuong)
    {
        if (giaoDich is null)
        {
            throw new InvalidOperationException("Hoàn lượng giữ cần giao dịch xử lý đơn.");
        }

        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE dbo.TON_BANH
            SET so_luong_dang_giu = so_luong_dang_giu - @luong, updated_at = SYSUTCDATETIME()
            WHERE banh_id = @banh AND @luong > 0 AND so_luong_dang_giu >= @luong;
            """);
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        lenh.Parameters.Add("@luong", SqlDbType.Int).Value = soLuong;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Không hoàn được lượng giữ. Giao dịch hủy đơn đã được hoàn tác.");
        }
    }

    /// <summary>Chốt bán nguyên tử, đồng thời giảm hiện có và đang giữ; lỗi phải rollback cùng đơn/COD.</summary>
    public void ChotSoLuongBan(int maBanh, int soLuong)
    {
        if (giaoDich is null)
        {
            throw new InvalidOperationException("Chốt bán cần giao dịch xử lý giao hàng.");
        }

        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE dbo.TON_BANH SET so_luong_hien_co=so_luong_hien_co-@luong,
                so_luong_dang_giu=so_luong_dang_giu-@luong,updated_at=SYSUTCDATETIME()
            WHERE banh_id=@banh AND @luong>0 AND so_luong_dang_giu>=@luong AND so_luong_hien_co>=@luong;
            """);
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        lenh.Parameters.Add("@luong", SqlDbType.Int).Value = soLuong;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Không đủ lượng đã giữ để chốt bán. Giao dịch đã được hoàn tác.");
        }
    }
}
