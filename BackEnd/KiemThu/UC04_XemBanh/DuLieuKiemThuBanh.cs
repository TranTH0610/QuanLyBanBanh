using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace LoViSong.KiemThu.UC04_XemBanh;

/// <summary>Tạo bánh kiểm tra có tiền tố riêng; chỉ dọn các dòng do lần chạy này tạo.</summary>
internal sealed class DuLieuKiemThuBanh
{
    private readonly string chuoiKetNoi;
    private string dauVetTonBanDau = string.Empty;

    public string TienTo { get; } = "xb_" + Guid.NewGuid().ToString("N")[..16];
    public Dictionary<string, int> CacMaBanh { get; } = [];
    public string TenBanhConHang { get; private set; } = string.Empty;
    public string TenDanhMuc { get; private set; } = string.Empty;

    /// <summary>Nhận chuỗi kết nối cục bộ mà không ghi giá trị ra log.</summary>
    public DuLieuKiemThuBanh(string ketNoi)
    {
        chuoiKetNoi = ketNoi;
    }

    /// <summary>Chuẩn bị các trạng thái công khai, hết hàng, tạm ngừng, danh mục ngừng và ảnh lỗi.</summary>
    public void TaoDuLieu()
    {
        using SqlConnection ketNoi = MoKetNoi();
        TenDanhMuc = TienTo + " Danh mục hoạt động";
        int danhMucHoatDong = TaoDanhMuc(ketNoi, TenDanhMuc, "ACTIVE");
        int danhMucNgung = TaoDanhMuc(ketNoi, TienTo + " Danh mục ngừng", "INACTIVE");
        TenBanhConHang = TienTo + " Bánh <img src=x onerror=window.maDoc=1>";
        ThemBanh(ketNoi, "conHang", danhMucHoatDong, TenBanhConHang, "DANG_BAN", 8, 3,
            "/Web/Assets/images/strawberry.jpg", "Mô tả thật <script>window.maDoc=1</script>");
        ThemBanh(ketNoi, "hetLuong", danhMucHoatDong, TienTo + " Hết số lượng", "DANG_BAN", 5, 5);
        ThemBanh(ketNoi, "hetTrangThai", danhMucHoatDong, TienTo + " Trạng thái hết hàng", "HET_HANG", 9, 1);
        ThemBanh(ketNoi, "tamNgung", danhMucHoatDong, TienTo + " Tạm ngừng", "TAM_NGUNG", 10, 0);
        ThemBanh(ketNoi, "danhMucNgung", danhMucNgung, TienTo + " Danh mục ngừng", "DANG_BAN", 6, 0);
        ThemBanh(ketNoi, "chuaCoTon", danhMucHoatDong, TienTo + " Chưa có tồn", "DANG_BAN", null, null);
        ThemBanh(ketNoi, "anhHong", danhMucHoatDong, TienTo + " Ảnh hỏng", "DANG_BAN", 3, 1,
            "/Web/Assets/images/anh-khong-ton-tai-uc04.jpg");
        ThemBanh(ketNoi, "anhSaiGiaoThuc", danhMucHoatDong, TienTo + " Ảnh sai giao thức", "DANG_BAN", 2, 0,
            "javascript:window.maDoc=1");
        dauVetTonBanDau = DocDauVetTon();
    }

    /// <summary>Tạo đúng bốn cột danh mục trong database hiện có.</summary>
    private int TaoDanhMuc(SqlConnection ketNoi, string tenDanhMuc, string trangThai)
    {
        using SqlCommand lenh = new("""
            INSERT INTO dbo.DANH_MUC_BANH (ten_danh_muc, mo_ta, trang_thai)
            OUTPUT INSERTED.danh_muc_id VALUES (@ten, NULL, @trang_thai);
            """, ketNoi);
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 100).Value = tenDanhMuc;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        int maDanhMuc = (int)lenh.ExecuteScalar()!;
        return maDanhMuc;
    }

    /// <summary>Tạo một bánh thử và tùy chọn dòng tồn; không dùng ID hoặc sản phẩm của người dùng.</summary>
    private void ThemBanh(
        SqlConnection ketNoi, string truongHop, int maDanhMuc, string tenBanh,
        string trangThai, int? hienCo, int? dangGiu, string? anh = null, string? moTa = null)
    {
        using SqlCommand lenh = new("""
            INSERT INTO dbo.BANH (danh_muc_id, ten_banh, don_gia_hien_hanh, mo_ta, hinh_anh_url, trang_thai_ban)
            OUTPUT INSERTED.banh_id VALUES (@danh_muc, @ten, @gia, @mo_ta, @anh, @trang_thai);
            """, ketNoi);
        lenh.Parameters.Add("@danh_muc", SqlDbType.Int).Value = maDanhMuc;
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 150).Value = tenBanh;
        SqlParameter gia = lenh.Parameters.Add("@gia", SqlDbType.Decimal);
        gia.Precision = 14;
        gia.Scale = 2;
        gia.Value = 395123.45m;
        lenh.Parameters.Add("@mo_ta", SqlDbType.NVarChar, 500).Value = (object?)moTa ?? DBNull.Value;
        lenh.Parameters.Add("@anh", SqlDbType.NVarChar, 300).Value = (object?)anh ?? DBNull.Value;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        int maBanh = (int)lenh.ExecuteScalar()!;
        CacMaBanh.Add(truongHop, maBanh);
        if (hienCo is null)
        {
            return;
        }

        using SqlCommand lenhTon = new("""
            INSERT INTO dbo.TON_BANH (banh_id, so_luong_hien_co, so_luong_dang_giu, updated_at)
            VALUES (@banh, @hien_co, @dang_giu, SYSUTCDATETIME());
            """, ketNoi);
        lenhTon.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        lenhTon.Parameters.Add("@hien_co", SqlDbType.Int).Value = hienCo.Value;
        lenhTon.Parameters.Add("@dang_giu", SqlDbType.Int).Value = dangGiu!.Value;
        lenhTon.ExecuteNonQuery();
    }

    /// <summary>Đổi trạng thái đúng một bánh thử để kiểm tra dữ liệu mới thay vì cache cũ.</summary>
    public void DoiTrangThaiBanh(string truongHop, string trangThai)
    {
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new("UPDATE dbo.BANH SET trang_thai_ban = @trang_thai WHERE banh_id = @ma;", ketNoi);
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = CacMaBanh[truongHop];
        lenh.ExecuteNonQuery();
    }

    /// <summary>Xác minh API hoặc Web chỉ xem bánh, không thay số lượng hoặc thời điểm tồn.</summary>
    public bool TonKhongThayDoi()
    {
        return dauVetTonBanDau == DocDauVetTon();
    }

    /// <summary>Đọc dấu vết các dòng tồn của riêng bộ kiểm tra theo thứ tự ổn định.</summary>
    private string DocDauVetTon()
    {
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new("""
            SELECT t.banh_id, t.so_luong_hien_co, t.so_luong_dang_giu, t.updated_at
            FROM dbo.TON_BANH t JOIN dbo.BANH b ON b.banh_id = t.banh_id
            WHERE LEFT(b.ten_banh, LEN(@tien_to)) = @tien_to ORDER BY t.banh_id;
            """, ketNoi);
        lenh.Parameters.Add("@tien_to", SqlDbType.NVarChar, 50).Value = TienTo;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<string> cacDong = [];
        while (dong.Read())
        {
            cacDong.Add(string.Join("|", dong.GetInt32(0), dong.GetInt32(1), dong.GetInt32(2),
                dong.GetDateTime(3).ToString("O", CultureInfo.InvariantCulture)));
        }

        return JsonSerializer.Serialize(cacDong);
    }

    /// <summary>Xóa tồn trước bánh và danh mục có tiền tố riêng, không reset hoặc xóa dữ liệu khác.</summary>
    public void DonDuLieu()
    {
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DELETE t FROM dbo.TON_BANH t JOIN dbo.BANH b ON b.banh_id = t.banh_id
                WHERE LEFT(b.ten_banh, LEN(@tien_to)) = @tien_to;
            DELETE FROM dbo.BANH WHERE LEFT(ten_banh, LEN(@tien_to)) = @tien_to;
            DELETE FROM dbo.DANH_MUC_BANH WHERE LEFT(ten_danh_muc, LEN(@tien_to)) = @tien_to;
            COMMIT;
            """, ketNoi);
        lenh.Parameters.Add("@tien_to", SqlDbType.NVarChar, 50).Value = TienTo;
        lenh.ExecuteNonQuery();
        Console.WriteLine("Đã dọn bánh, danh mục và tồn kiểm tra UC-04.");
    }

    /// <summary>Mở kết nối và giao quyền giải phóng cho phương thức gọi.</summary>
    private SqlConnection MoKetNoi()
    {
        SqlConnection ketNoi = new(chuoiKetNoi);
        ketNoi.Open();
        return ketNoi;
    }
}
