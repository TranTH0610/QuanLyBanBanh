using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Kho bánh dùng chung UC-04/05/15; mọi thao tác ghi phải thuộc giao dịch BLL.</summary>
public sealed class KhoBanh : IKhoBanh
{
    private readonly SqlConnectionFactory boTaoKetNoi;
    private readonly GiaoDichDuLieu? giaoDich;

    /// <summary>Nhận bộ tạo kết nối dùng chung.</summary>
    public KhoBanh(SqlConnectionFactory boKetNoi, GiaoDichDuLieu? giaoDichDuLieu = null)
    {
        boTaoKetNoi = boKetNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>UC-15: danh sách nội bộ bao gồm bánh ngừng bán và danh mục không hoạt động.</summary>
    public List<Banh> LayQuanLy(string tuKhoa)
    {
        using var ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT banh_id,danh_muc_id,ten_banh,don_gia_hien_hanh,mo_ta,hinh_anh_url,trang_thai_ban
            FROM dbo.BANH WHERE @tu=N'' OR CHARINDEX(@tu,ten_banh)>0 ORDER BY banh_id;
            """, ketNoi);
        lenh.Parameters.Add("@tu", SqlDbType.NVarChar, 150).Value = tuKhoa;
        using var dong = lenh.ExecuteReader();
        List<Banh> cacBanh = new();
        while (dong.Read())
        {
            cacBanh.Add(DocBanh(dong));
        }
        return cacBanh;
    }

    /// <summary>Khóa khoảng tên trong giao dịch tạo; UNIQUE tiếp tục chặn trùng khi sửa.</summary>
    public bool KiemTraTrungTen(string tenBanh)
    {
        using var lenh = LenhGhi("SELECT COUNT(*) FROM dbo.BANH WITH (UPDLOCK,HOLDLOCK) WHERE ten_banh=@ten;");
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 150).Value = tenBanh;
        return (int)lenh.ExecuteScalar()! > 0;
    }

    /// <summary>Tạo dòng bánh; mã do IDENTITY sinh, không nhận mã tự nhập từ giao diện.</summary>
    public int TaoBanh(Banh banh)
    {
        using var lenh = LenhGhi("""
            INSERT dbo.BANH(danh_muc_id,ten_banh,don_gia_hien_hanh,mo_ta,hinh_anh_url,trang_thai_ban)
            OUTPUT INSERTED.banh_id VALUES(@danh_muc,@ten,@gia,@mo_ta,@anh,N'DANG_BAN');
            """);
        ThemThongTin(lenh, banh);
        return (int)lenh.ExecuteScalar()!;
    }

    /// <summary>Chỉ cập nhật BANH, không sửa giá hoặc tên đã chụp trong CHI_TIET_DON.</summary>
    public void CapNhatThongTin(Banh banh)
    {
        using var lenh = LenhGhi("""
            UPDATE dbo.BANH SET danh_muc_id=@danh_muc,ten_banh=@ten,don_gia_hien_hanh=@gia,
                mo_ta=@mo_ta,hinh_anh_url=@anh WHERE banh_id=@ma;
            """);
        ThemThongTin(lenh, banh);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = banh.MaBanh;
        if (lenh.ExecuteNonQuery() != 1) throw new InvalidOperationException("Bánh không còn tồn tại.");
    }

    /// <summary>Đổi trạng thái trong giao dịch cập nhật bánh.</summary>
    public void DoiTrangThaiBan(int maBanh, string trangThaiMoi)
    {
        using var lenh = LenhGhi("UPDATE dbo.BANH SET trang_thai_ban=@trang_thai WHERE banh_id=@ma;");
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maBanh;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThaiMoi;
        if (lenh.ExecuteNonQuery() != 1) throw new InvalidOperationException("Bánh không còn tồn tại.");
    }

    /// <summary>Bắt buộc dùng giao dịch do BLL mở cho mọi thao tác ghi.</summary>
    private SqlCommand LenhGhi(string sql)
    {
        return giaoDich?.TaoLenhGhi(sql) ?? throw new InvalidOperationException("Ghi bánh cần giao dịch dữ liệu.");
    }

    /// <summary>Gắn tham số có kiểu và độ chính xác đúng schema cho cả thêm và sửa.</summary>
    private static void ThemThongTin(SqlCommand lenh, Banh banh)
    {
        lenh.Parameters.Add("@danh_muc", SqlDbType.Int).Value = banh.MaDanhMuc;
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 150).Value = banh.TenBanh;
        var gia = lenh.Parameters.Add("@gia", SqlDbType.Decimal);
        gia.Precision = 14;
        gia.Scale = 2;
        gia.Value = banh.DonGiaHienHanh;
        lenh.Parameters.Add("@mo_ta", SqlDbType.NVarChar, 500).Value = (object?)banh.MoTa ?? DBNull.Value;
        lenh.Parameters.Add("@anh", SqlDbType.NVarChar, 300).Value = (object?)banh.DuongDanHinhAnh ?? DBNull.Value;
    }

    /// <summary>Đọc cả DANG_BAN và HET_HANG trong danh mục ACTIVE; giữ thứ tự ổn định theo mã.</summary>
    public List<Banh> LayDangBan()
    {
        return TimKiem(string.Empty, null);
    }

    /// <summary>Dùng tham số SQL và CHARINDEX để %, _ hoặc [ được tìm như ký tự thường.</summary>
    public List<Banh> TimKiem(string tuKhoa, int? maDanhMuc)
    {
        // So khớp Unicode không phân biệt hoa/thường, vẫn phân biệt dấu tiếng Việt.
        const string cauLenh = """
            SELECT b.banh_id, b.danh_muc_id, b.ten_banh, b.don_gia_hien_hanh,
                b.mo_ta, b.hinh_anh_url, b.trang_thai_ban
            FROM dbo.BANH b JOIN dbo.DANH_MUC_BANH d ON d.danh_muc_id = b.danh_muc_id
            WHERE b.trang_thai_ban IN (N'DANG_BAN', N'HET_HANG') AND d.trang_thai = N'ACTIVE'
                AND (@danh_muc IS NULL OR b.danh_muc_id = @danh_muc)
                AND (@tu_khoa = N'' OR CHARINDEX(@tu_khoa, b.ten_banh COLLATE Latin1_General_100_CI_AS) > 0)
            ORDER BY b.banh_id;
            """;
        using SqlConnection ketNoi = boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@tu_khoa", SqlDbType.NVarChar, 150).Value = tuKhoa;
        lenh.Parameters.Add("@danh_muc", SqlDbType.Int).Value = (object?)maDanhMuc ?? DBNull.Value;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<Banh> cacBanh = [];
        while (dong.Read())
        {
            cacBanh.Add(DocBanh(dong));
        }

        return cacBanh;
    }

    /// <summary>Tìm bánh bằng tham số SQL; không tự loại bánh tạm ngừng để các UC quản lý dùng lại.</summary>
    public Banh? TimTheoMa(int maBanh)
    {
        string khoa = giaoDich?.DangThucHien == true ? " WITH (UPDLOCK,HOLDLOCK) " : " ";
        string cauLenh = """
            SELECT banh_id, danh_muc_id, ten_banh, don_gia_hien_hanh, mo_ta, hinh_anh_url, trang_thai_ban
            FROM dbo.BANH
            """ + khoa + "WHERE banh_id=@ma;";
        using SqlConnection? ketNoi = giaoDich?.DangThucHien == true ? null : boTaoKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich?.DangThucHien == true ? giaoDich.TaoLenhGhi(cauLenh) : new(cauLenh, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maBanh;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return DocBanh(dong);
    }

    /// <summary>Ánh xạ cùng một cấu trúc hàng cho cả truy vấn danh sách và chi tiết.</summary>
    private Banh DocBanh(SqlDataReader dong)
    {
        return new Banh(this)
        {
            MaBanh = dong.GetInt32(0),
            MaDanhMuc = dong.GetInt32(1),
            TenBanh = dong.GetString(2),
            DonGiaHienHanh = dong.GetDecimal(3),
            MoTa = dong.IsDBNull(4) ? null : dong.GetString(4),
            DuongDanHinhAnh = dong.IsDBNull(5) ? null : dong.GetString(5),
            TrangThaiBan = dong.GetString(6)
        };
    }
}
