using System.Data;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.KiemThu.UC04_XemBanh;
using Microsoft.Data.SqlClient;

namespace LoViSong.KiemThu.UC06_DatBanh;

/// <summary>Chỉ tạo/dọn khách, đơn và bánh của lần kiểm tra UC-06.</summary>
internal sealed class DuLieuDatBanh
{
    private readonly string ketNoi;
    public string TienTo { get; } = "db_" + Guid.NewGuid().ToString("N")[..16];
    public string MatKhau { get; } = "DatBanh@" + Guid.NewGuid().ToString("N");
    public DuLieuKiemThuBanh Banh { get; }
    public Dictionary<string, PhanHoiDangNhap> CacPhien { get; } = new();

    /// <summary>Nhận cấu hình kín và dùng lại bộ bánh thử, không sao chép fixture UC-04.</summary>
    public DuLieuDatBanh(string chuoiKetNoi)
    {
        ketNoi = chuoiKetNoi;
        Banh = new DuLieuKiemThuBanh(chuoiKetNoi);
    }

    /// <summary>Tạo hai khách qua API đăng ký/đăng nhập chỉ để chuẩn bị đặt đơn.</summary>
    public async Task TaoAsync(HttpClient khach)
    {
        Banh.TaoDuLieu();
        foreach (string ten in new[] { "a", "b" })
        {
            using HttpResponseMessage dangKy = await khach.PostAsJsonAsync("/api/dang-ky", new
            {
                TenDangNhap = TienTo + ten, MatKhau, XacNhanMatKhau = MatKhau,
                HoTen = "Khách đặt thử " + ten, SoDienThoai = "09" + Random.Shared.NextInt64(10000000, 99999999)
            });
            dangKy.EnsureSuccessStatusCode();
            using HttpResponseMessage dangNhap = await khach.PostAsJsonAsync("/api/dang-nhap", new
            {
                TenDangNhap = TienTo + ten, MatKhau
            });
            dangNhap.EnsureSuccessStatusCode();
            CacPhien.Add(ten, (await dangNhap.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!);
        }
    }

    /// <summary>Thực hiện SQL có tham số chỉ trên dữ liệu thử được bên gọi chỉ định.</summary>
    public object? Sql(string cauLenh, params (string Ten, object GiaTri)[] thamSo)
    {
        using SqlConnection conn = new(ketNoi);
        conn.Open();
        using SqlCommand lenh = new(cauLenh, conn);
        foreach (var giaTri in thamSo)
        {
            lenh.Parameters.AddWithValue(giaTri.Ten, giaTri.GiaTri);
        }
        return lenh.ExecuteScalar();
    }

    /// <summary>Chụp dữ liệu thật để so sánh trước/sau lỗi, gồm thời điểm tồn và các mục giỏ.</summary>
    public string DauVet()
    {
        return (string)Sql("""
            SELECT (SELECT t.* FROM dbo.TON_BANH t JOIN dbo.BANH b ON b.banh_id=t.banh_id
                    WHERE LEFT(b.ten_banh,LEN(@banh))=@banh ORDER BY t.banh_id FOR JSON PATH) AS ton,
                (SELECT g.gio_hang_id,m.banh_id,m.so_luong,m.don_gia_tam_tinh
                    FROM dbo.GIO_HANG g JOIN dbo.KHACH_HANG k ON k.khach_hang_id=g.khach_hang_id
                    JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
                    LEFT JOIN dbo.MUC_GIO_HANG m ON m.gio_hang_id=g.gio_hang_id
                    WHERE a.ten_dang_nhap IN (@a,@b) ORDER BY g.gio_hang_id,m.banh_id FOR JSON PATH) AS gio,
                (SELECT d.* FROM dbo.DON_HANG d JOIN dbo.KHACH_HANG k ON k.khach_hang_id=d.khach_hang_id
                    JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
                    WHERE a.ten_dang_nhap IN (@a,@b) FOR JSON PATH) AS don
            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER;
            """, ("@banh", Banh.TienTo), ("@a", TienTo + "a"), ("@b", TienTo + "b"))!;
    }

    /// <summary>Dọn đơn và mục giỏ thử giữa các tình huống; khôi phục tồn riêng của bộ bánh thử.</summary>
    public void LamSachTinhHuong()
    {
        Sql("""
            DECLARE @khach TABLE(id INT);
            INSERT INTO @khach SELECT k.khach_hang_id FROM dbo.KHACH_HANG k JOIN dbo.TAI_KHOAN a
                ON a.tai_khoan_id=k.tai_khoan_id WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE l FROM dbo.LICH_SU_DON l JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
                WHERE d.khach_hang_id IN (SELECT id FROM @khach);
            DELETE c FROM dbo.CHI_TIET_DON c JOIN dbo.DON_HANG d ON d.don_hang_id=c.don_hang_id
                WHERE d.khach_hang_id IN (SELECT id FROM @khach);
            DELETE FROM dbo.DON_HANG WHERE khach_hang_id IN (SELECT id FROM @khach);
            DELETE m FROM dbo.MUC_GIO_HANG m JOIN dbo.GIO_HANG g ON g.gio_hang_id=m.gio_hang_id
                WHERE g.khach_hang_id IN (SELECT id FROM @khach);
            UPDATE dbo.TON_BANH SET so_luong_hien_co=8,so_luong_dang_giu=3,updated_at=SYSUTCDATETIME() WHERE banh_id=@banh;
            UPDATE dbo.TON_BANH SET so_luong_hien_co=3,so_luong_dang_giu=1,updated_at=SYSUTCDATETIME() WHERE banh_id=@khac;
            UPDATE dbo.BANH SET don_gia_hien_hanh=395123.45,trang_thai_ban=N'DANG_BAN' WHERE banh_id IN (@banh,@khac);
            """, ("@a", TienTo + "a"), ("@b", TienTo + "b"),
            ("@banh", Banh.CacMaBanh["conHang"]), ("@khac", Banh.CacMaBanh["anhHong"]));
    }

    /// <summary>Dọn thứ tự khóa ngoại đúng dữ liệu đã tạo; không reset hoặc đụng đơn/tài khoản thật.</summary>
    public void DonDuLieu()
    {
        if (Banh.CacMaBanh.Count > 0)
        {
            LamSachTinhHuong();
        }
        Sql("""
            DELETE g FROM dbo.GIO_HANG g JOIN dbo.KHACH_HANG k ON k.khach_hang_id=g.khach_hang_id
                JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE d FROM dbo.DIA_CHI_GIAO d JOIN dbo.KHACH_HANG k ON k.khach_hang_id=d.khach_hang_id
                JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE k FROM dbo.KHACH_HANG k JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
                WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap IN (@a,@b);
            """, ("@a", TienTo + "a"), ("@b", TienTo + "b"));
        Banh.DonDuLieu();
    }
}
