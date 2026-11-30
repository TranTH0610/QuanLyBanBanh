using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Truy cập GIO_HANG và thêm/xóa mục thật, không tác động TON_BANH.</summary>
public sealed class KhoGioHang : IKhoGioHang
{
    private readonly SqlConnectionFactory boTaoKetNoi;
    private readonly GiaoDichDuLieu giaoDich;
    private readonly MucGioHang lopMucGioHang;

    /// <summary>Nhận bộ tạo kết nối đọc và giao dịch dùng chung khi ghi.</summary>
    public KhoGioHang(SqlConnectionFactory boKetNoi, GiaoDichDuLieu giaoDichDuLieu, MucGioHang mucGioHang)
    {
        boTaoKetNoi = boKetNoi;
        giaoDich = giaoDichDuLieu;
        lopMucGioHang = mucGioHang;
    }

    /// <summary>Đọc giỏ của khách mà không tạo hoặc sửa thời điểm cập nhật.</summary>
    public GioHang? TimTheoKhach(int maKhachHang)
    {
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT gio_hang_id, khach_hang_id, updated_at FROM dbo.GIO_HANG WHERE khach_hang_id = @khach;
            """, ketNoi);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return new GioHang(this, lopMucGioHang)
        {
            MaGioHang = dong.GetInt32(0),
            MaKhachHang = dong.GetInt32(1),
            ThoiDiemCapNhat = dong.GetDateTime(2)
        };
    }

    /// <summary>Giữ khóa cùng khách để tránh tạo hai giỏ hoặc cộng thiếu số lượng khi gửi đồng thời.</summary>
    public void KhoaTheoKhach(int maKhachHang)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            SELECT k.khach_hang_id FROM dbo.KHACH_HANG k WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
            WHERE k.khach_hang_id = @khach AND k.trang_thai = N'NORMAL'
                AND t.trang_thai = N'ACTIVE' AND t.vai_tro = N'KHACH_HANG';
            """);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        if (lenh.ExecuteScalar() is null)
        {
            throw new UnauthorizedAccessException("Hồ sơ không còn hoạt động.");
        }
    }

    /// <summary>Lưu số lượng cuối của Domain; kiểm tra lại điều kiện ghi để chặn dữ liệu vừa đổi.</summary>
    public int LuuMuc(int maKhachHang, MucGioHang muc)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            DECLARE @gio INT, @kha_dung INT;
            SELECT @gio = gio_hang_id FROM dbo.GIO_HANG WHERE khach_hang_id = @khach;
            SELECT @kha_dung = t.so_luong_hien_co - t.so_luong_dang_giu
            FROM dbo.BANH b JOIN dbo.TON_BANH t ON t.banh_id = b.banh_id
            JOIN dbo.DANH_MUC_BANH d ON d.danh_muc_id = b.danh_muc_id
            WHERE b.banh_id = @banh AND b.trang_thai_ban = N'DANG_BAN' AND d.trang_thai = N'ACTIVE';
            IF @kha_dung IS NULL OR @so_luong > @kha_dung
                THROW 51007, N'Số lượng bánh khả dụng không đủ hoặc bánh đã ngừng bán.', 1;
            IF @gio IS NULL
            BEGIN
                INSERT INTO dbo.GIO_HANG (khach_hang_id, updated_at) VALUES (@khach, SYSUTCDATETIME());
                SET @gio = CAST(SCOPE_IDENTITY() AS INT);
            END;
            UPDATE dbo.MUC_GIO_HANG SET so_luong = @so_luong, don_gia_tam_tinh = @gia
            WHERE gio_hang_id = @gio AND banh_id = @banh;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.MUC_GIO_HANG (gio_hang_id, banh_id, so_luong, don_gia_tam_tinh)
                VALUES (@gio, @banh, @so_luong, @gia);
            SELECT @gio;
            """);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = muc.MaBanh;
        lenh.Parameters.Add("@so_luong", SqlDbType.Int).Value = muc.SoLuong;
        SqlParameter gia = lenh.Parameters.Add("@gia", SqlDbType.Decimal);
        gia.Precision = 14;
        gia.Scale = 2;
        gia.Value = muc.DonGiaTamTinh;
        int maGioHang = (int)lenh.ExecuteScalar()!;
        CapNhatThoiDiem(giaoDich, maGioHang);
        return maGioHang;
    }

    /// <summary>Xóa một mục đã xác định theo giỏ của chủ phiên và cập nhật thời điểm sau khi xóa.</summary>
    public void XoaBanh(int maGioHang, int maBanh)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi(
            "DELETE FROM dbo.MUC_GIO_HANG WHERE gio_hang_id = @gio AND banh_id = @banh;");
        lenh.Parameters.Add("@gio", SqlDbType.Int).Value = maGioHang;
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new KeyNotFoundException("Bánh không có trong giỏ của bạn.");
        }

        CapNhatThoiDiem(giaoDich, maGioHang);
    }

    /// <summary>Dùng một lệnh cập nhật thời điểm cho cả thêm, sửa số lượng và xóa.</summary>
    internal static void CapNhatThoiDiem(GiaoDichDuLieu giaoDich, int maGioHang)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi(
            "UPDATE dbo.GIO_HANG SET updated_at = SYSUTCDATETIME() WHERE gio_hang_id = @gio;");
        lenh.Parameters.Add("@gio", SqlDbType.Int).Value = maGioHang;
        lenh.ExecuteNonQuery();
    }
}
