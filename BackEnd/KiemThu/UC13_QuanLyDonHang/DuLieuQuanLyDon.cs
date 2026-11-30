using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.KiemThu.UC09_KetQuaGiaoHang;
using Microsoft.AspNetCore.Identity;

namespace LoViSong.KiemThu.UC13_QuanLyDonHang;

/// <summary>Dùng lại fixture khách/bánh/giao hàng, chỉ bổ sung nhân viên và tạo đơn chờ thật.</summary>
internal sealed class DuLieuQuanLyDon
{
    public DuLieuGiaoHang GiaoHang { get; }
    public Dictionary<string, PhanHoiDangNhap> CacNhanVien { get; } = new();
    public Dictionary<string, int> MaNhanVien { get; } = new();

    /// <summary>Nhận cấu hình cục bộ, không in chuỗi kết nối.</summary>
    public DuLieuQuanLyDon(string ketNoi)
    {
        GiaoHang = new(ketNoi);
    }

    /// <summary>Tạo hai nhân viên tạm và đăng nhập thật để kiểm tra cạnh tranh.</summary>
    public async Task TaoAsync(HttpClient http)
    {
        await GiaoHang.TaoAsync(http);
        foreach (string ten in new[] { "nv1", "nv2" })
        {
            int ma = (int)GiaoHang.Don.Sql("""
                INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
                VALUES(@ten,@bam,N'NHAN_VIEN',N'ACTIVE',SYSUTCDATETIME());
                DECLARE @tk INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
                OUTPUT INSERTED.nhan_vien_id VALUES(@tk,@ten,N'CUA_HANG',@sdt,N'ACTIVE');
                """, ("@ten", GiaoHang.Don.TienTo + ten),
                ("@bam", new PasswordHasher<object>().HashPassword(new object(), GiaoHang.Don.MatKhau)),
                ("@sdt", "03" + Random.Shared.NextInt64(10000000, 99999999)))!;
            MaNhanVien.Add(ten, ma);
            using var phanHoi = await http.PostAsJsonAsync("/api/dang-nhap", new { TenDangNhap = GiaoHang.Don.TienTo + ten, GiaoHang.Don.MatKhau });
            phanHoi.EnsureSuccessStatusCode();
            CacNhanVien.Add(ten, (await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!);
        }

        foreach (string tenBanh in new[] { "conHang", "anhHong" })
        {
            GiaoHang.Don.Sql("UPDATE dbo.TON_BANH SET so_luong_hien_co=so_luong_hien_co+100 WHERE banh_id=@ma",
                ("@ma", GiaoHang.Don.Banh.CacMaBanh[tenBanh]));
        }
    }

    /// <summary>Tạo đơn chờ qua UC-06, không chèn thẳng phân công hoặc trạng thái cần kiểm tra.</summary>
    public async Task<PhanHoiDonDaDat> TaoDonAsync(HttpClient http, int soLuong = 1)
    {
        using HttpClient khach = new() { BaseAddress = http.BaseAddress };
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GiaoHang.Don.CacPhien["a"].MaTruyCap);
        foreach (string ten in new[] { "conHang", "anhHong" })
        {
            using var them = await khach.PostAsJsonAsync("/api/khach-hang/gio-hang/muc", new { MaBanh = GiaoHang.Don.Banh.CacMaBanh[ten], SoLuong = soLuong });
            them.EnsureSuccessStatusCode();
        }
        var xem = (await khach.GetFromJsonAsync<PhanHoiXemTruocDatBanh>("/api/khach-hang/dat-banh/xem-truoc"))!;
        using var dat = await khach.PostAsJsonAsync("/api/khach-hang/dat-banh", new
        {
            xem.MaXacNhan, NguoiNhan = "Người nhận <b>thử</b>", SoDienThoaiNhan = "0900000000",
            DiaChiDayDu = "Địa chỉ kiểm tra UC-13", GhiChu = "Ghi chú gốc <script>window.maDoc=1</script>"
        });
        dat.EnsureSuccessStatusCode();
        return (await dat.Content.ReadFromJsonAsync<PhanHoiDonDaDat>())!;
    }

    /// <summary>Chụp số lượng tồn theo thứ tự mã, gồm cả lượng giữ cho đơn khác.</summary>
    public Dictionary<int, (int HienCo, int DangGiu)> LayTon()
    {
        string noiDung = (string)GiaoHang.Don.Sql("""
            SELECT banh_id AS ma,so_luong_hien_co AS hienCo,so_luong_dang_giu AS dangGiu
            FROM dbo.TON_BANH WHERE banh_id IN (@a,@b) ORDER BY banh_id FOR JSON PATH;
            """, ("@a", GiaoHang.Don.Banh.CacMaBanh["conHang"]), ("@b", GiaoHang.Don.Banh.CacMaBanh["anhHong"]))!;
        using var json = JsonDocument.Parse(noiDung);
        return json.RootElement.EnumerateArray().ToDictionary(dong => dong.GetProperty("ma").GetInt32(),
            dong => (dong.GetProperty("hienCo").GetInt32(), dong.GetProperty("dangGiu").GetInt32()));
    }

    /// <summary>Chụp cả nhật ký tồn bên cạnh đơn/lần giao/phiếu để kiểm tra rollback.</summary>
    public string DauVet()
    {
        return GiaoHang.DauVet() + GiaoHang.Don.Sql("""
            SELECT * FROM dbo.NHAT_KY_TON WHERE created_by_fk IN (@a,@b)
            ORDER BY nhat_ky_ton_id FOR JSON PATH;
            """, ("@a", MaNhanVien["nv1"]), ("@b", MaNhanVien["nv2"]));
    }

    /// <summary>Dọn đúng nhật ký/nhân viên tạm rồi dùng lại phần dọn fixture đã có.</summary>
    public void DonDuLieu()
    {
        GiaoHang.Don.Sql("""
            DELETE j FROM dbo.NHAT_KY_TON j JOIN dbo.NHAN_VIEN n ON n.nhan_vien_id=j.created_by_fk
                JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id WHERE a.ten_dang_nhap IN (@a,@b);
            """, ("@a", GiaoHang.Don.TienTo + "nv1"), ("@b", GiaoHang.Don.TienTo + "nv2"));
        GiaoHang.DonDuLieu();
        GiaoHang.Don.Sql("""
            DELETE n FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap IN (@a,@b);
            """, ("@a", GiaoHang.Don.TienTo + "nv1"), ("@b", GiaoHang.Don.TienTo + "nv2"));
    }
}
