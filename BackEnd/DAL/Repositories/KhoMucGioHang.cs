using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc và sửa MUC_GIO_HANG thật, luôn dùng khóa ghép giỏ/bánh.</summary>
public sealed class KhoMucGioHang : IKhoMucGioHang
{
    private readonly SqlConnectionFactory boTaoKetNoi;
    private readonly GiaoDichDuLieu giaoDich;
    private readonly Banh lopBanh;
    private readonly IKhoDanhMucBanh khoDanhMuc;
    private readonly IKhoTonBanh khoTonBanh;

    /// <summary>Nhận kết nối/giao dịch và phụ thuộc để khôi phục mục giỏ có hành vi Domain đầy đủ.</summary>
    public KhoMucGioHang(SqlConnectionFactory boKetNoi, GiaoDichDuLieu giaoDichDuLieu,
        Banh banh, IKhoDanhMucBanh khoDanhMucBanh, IKhoTonBanh khoLuuTruTon)
    {
        boTaoKetNoi = boKetNoi;
        giaoDich = giaoDichDuLieu;
        lopBanh = banh;
        khoDanhMuc = khoDanhMucBanh;
        khoTonBanh = khoLuuTruTon;
    }

    /// <summary>Lấy các mục của một giỏ theo thứ tự mã bánh.</summary>
    public List<MucGioHang> LayTheoGio(int maGioHang)
    {
        return DocCacMuc(maGioHang, null);
    }

    /// <summary>Tìm đúng một mục bằng khóa ghép.</summary>
    public MucGioHang? TimMuc(int maGioHang, int maBanh)
    {
        return DocCacMuc(maGioHang, maBanh).FirstOrDefault();
    }

    /// <summary>Lưu số lượng đã được Domain kiểm tra; điều kiện SQL bảo vệ khi trạng thái/tồn vừa đổi.</summary>
    public void CapNhatSoLuong(int maGioHang, int maBanh, int soLuongMoi)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE m SET so_luong = @so_luong
            FROM dbo.MUC_GIO_HANG m JOIN dbo.BANH b ON b.banh_id = m.banh_id
            JOIN dbo.TON_BANH t ON t.banh_id = b.banh_id
            JOIN dbo.DANH_MUC_BANH d ON d.danh_muc_id = b.danh_muc_id
            WHERE m.gio_hang_id = @gio AND m.banh_id = @banh AND b.trang_thai_ban = N'DANG_BAN'
                AND d.trang_thai = N'ACTIVE' AND @so_luong <= t.so_luong_hien_co - t.so_luong_dang_giu;
            """);
        lenh.Parameters.Add("@gio", SqlDbType.Int).Value = maGioHang;
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        lenh.Parameters.Add("@so_luong", SqlDbType.Int).Value = soLuongMoi;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Số lượng bánh khả dụng không đủ hoặc bánh đã ngừng bán.");
        }

        KhoGioHang.CapNhatThoiDiem(giaoDich, maGioHang);
    }

    /// <summary>Dùng chung truy vấn và ánh xạ cho lấy danh sách hoặc tìm mục.</summary>
    private List<MucGioHang> DocCacMuc(int maGioHang, int? maBanh)
    {
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT gio_hang_id, banh_id, so_luong, don_gia_tam_tinh
            FROM dbo.MUC_GIO_HANG WHERE gio_hang_id = @gio AND (@banh IS NULL OR banh_id = @banh)
            ORDER BY banh_id;
            """, ketNoi);
        lenh.Parameters.Add("@gio", SqlDbType.Int).Value = maGioHang;
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = (object?)maBanh ?? DBNull.Value;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<MucGioHang> cacMuc = [];
        while (dong.Read())
        {
            cacMuc.Add(new MucGioHang(this, lopBanh, khoDanhMuc, khoTonBanh)
            {
                MaGioHang = dong.GetInt32(0),
                MaBanh = dong.GetInt32(1),
                SoLuong = dong.GetInt32(2),
                DonGiaTamTinh = dong.GetDecimal(3)
            });
        }

        return cacMuc;
    }
}
