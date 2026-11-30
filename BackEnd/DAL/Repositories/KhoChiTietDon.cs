using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc/ghi đúng sáu cột CHI_TIET_DON, luôn giữ snapshot tên và giá.</summary>
public sealed class KhoChiTietDon : IKhoChiTietDon
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối đọc và giao dịch dùng chung của UC đặt đơn.</summary>
    public KhoChiTietDon(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>UC-12.3: mỗi chi tiết chỉ lấy một lần theo phiếu thu đủ đầu tiên của đơn.</summary>
    public List<ChiTietDon> LayChiTietDaBan(DateTime tuNgay, DateTime denNgay)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(KhoPhieuThuCOD.TruyVanPhieuHopLe + """
            SELECT c.don_hang_id,c.banh_id,c.ten_banh_dat,c.don_gia_dat,c.so_luong_dat,c.thanh_tien
            FROM dbo.CHI_TIET_DON c JOIN PhieuHopLe p ON p.don_hang_id=c.don_hang_id
            WHERE p.thu_tu=1 AND p.thoi_diem_thu>=@tu AND p.thoi_diem_thu<=@den
            ORDER BY c.don_hang_id,c.banh_id;
            """, ketNoi);
        lenh.Parameters.Add("@tu", SqlDbType.DateTime2).Value = tuNgay;
        lenh.Parameters.Add("@den", SqlDbType.DateTime2).Value = denNgay;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<ChiTietDon> ketQua = new();
        while (dong.Read())
        {
            ketQua.Add(new ChiTietDon(this)
            {
                MaDonHang = dong.GetInt32(0),
                MaBanh = dong.GetInt32(1),
                TenBanhLucDat = dong.GetString(2),
                DonGiaLucDat = dong.GetDecimal(3),
                SoLuongDat = dong.GetInt32(4),
                ThanhTien = dong.GetDecimal(5)
            });
        }

        return ketQua;
    }

    /// <summary>Lưu thành tiền Domain đã tính trong cùng transaction với đơn và giữ tồn.</summary>
    public void TaoChiTiet(ChiTietDon chiTiet)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT INTO dbo.CHI_TIET_DON (don_hang_id, banh_id, ten_banh_dat, don_gia_dat, so_luong_dat, thanh_tien)
            VALUES (@don, @banh, @ten, @gia, @luong, @tien);
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = chiTiet.MaDonHang;
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = chiTiet.MaBanh;
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 150).Value = chiTiet.TenBanhLucDat;
        lenh.Parameters.Add("@luong", SqlDbType.Int).Value = chiTiet.SoLuongDat;
        ThemTien(lenh, "@gia", chiTiet.DonGiaLucDat);
        ThemTien(lenh, "@tien", chiTiet.ThanhTien);
        lenh.ExecuteNonQuery();
    }

    /// <summary>Đọc đúng kết nối transaction khi lấy kết quả chống gửi lặp.</summary>
    public List<ChiTietDon> DocKetQua(int maDonHang, bool trongGiaoDich)
    {
        const string sql = """
            SELECT don_hang_id, banh_id, ten_banh_dat, don_gia_dat, so_luong_dat, thanh_tien
            FROM dbo.CHI_TIET_DON WHERE don_hang_id = @don ORDER BY banh_id;
            """;
        using SqlConnection? ketNoi = trongGiaoDich ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = trongGiaoDich ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<ChiTietDon> ketQua = new();
        while (dong.Read())
        {
            ketQua.Add(new ChiTietDon(this)
            {
                MaDonHang = dong.GetInt32(0),
                MaBanh = dong.GetInt32(1),
                TenBanhLucDat = dong.GetString(2),
                DonGiaLucDat = dong.GetDecimal(3),
                SoLuongDat = dong.GetInt32(4),
                ThanhTien = dong.GetDecimal(5)
            });
        }

        return ketQua;
    }

    /// <summary>Dùng chung precision/scale đúng schema cho các khoản tiền đơn.</summary>
    internal static void ThemTien(SqlCommand lenh, string ten, decimal giaTri)
    {
        SqlParameter thamSo = lenh.Parameters.Add(ten, SqlDbType.Decimal);
        thamSo.Precision = 14;
        thamSo.Scale = 2;
        thamSo.Value = giaTri;
    }
}
