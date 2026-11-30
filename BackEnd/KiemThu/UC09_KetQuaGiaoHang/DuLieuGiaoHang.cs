using System.Net.Http.Json;
using System.Net.Http.Headers;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.KiemThu.UC06_DatBanh;
using Microsoft.AspNetCore.Identity;

namespace LoViSong.KiemThu.UC09_KetQuaGiaoHang;

/// <summary>Tạo/dọn riêng người giao, phân công và đơn thử; không thao tác dữ liệu mẫu thường trực.</summary>
internal sealed class DuLieuGiaoHang
{
    public DuLieuDatBanh Don { get; }
    public Dictionary<string, PhanHoiDangNhap> CacPhien { get; } = new();
    public Dictionary<string, int> CacNguoiGiao { get; } = new();

    /// <summary>Dùng lại fixture đơn/bánh để kiểm tra nối UC-06 → UC-09.</summary>
    public DuLieuGiaoHang(string ketNoi)
    {
        Don = new DuLieuDatBanh(ketNoi);
    }

    /// <summary>Tạo hai hồ sơ giao hàng và đăng nhập qua API thật bằng mật khẩu tạm ngẫu nhiên.</summary>
    public async Task TaoAsync(HttpClient http)
    {
        await Don.TaoAsync(http);
        PasswordHasher<object> boBam = new();
        foreach (string ten in new[] { "a", "b" })
        {
            int ma = (int)Don.Sql("""
                INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
                    VALUES(@ten,@bam,N'GIAO_HANG',N'ACTIVE',SYSUTCDATETIME());
                DECLARE @tai_khoan INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
                    OUTPUT INSERTED.nhan_vien_id VALUES(@tai_khoan,@ho_ten,N'GIAO_HANG',@sdt,N'ACTIVE');
                """, ("@ten", Don.TienTo + "gh_" + ten), ("@bam", boBam.HashPassword(new object(), Don.MatKhau)),
                ("@ho_ten", "Người giao thử " + ten), ("@sdt", "08" + Random.Shared.NextInt64(10000000, 99999999)))!;
            CacNguoiGiao.Add(ten, ma);
            using var phanHoi = await http.PostAsJsonAsync("/api/dang-nhap", new { TenDangNhap = Don.TienTo + "gh_" + ten, Don.MatKhau });
            phanHoi.EnsureSuccessStatusCode();
            CacPhien.Add(ten, (await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!);
        }
    }

    /// <summary>Tạo đơn thật hai bánh, sau đó chuẩn bị phân công làm tiền điều kiện UC-09.</summary>
    public async Task<(PhanHoiDonDaDat Don, int MaLan)> TaoPhanCongAsync(HttpClient http, string nguoiGiao = "a")
    {
        using HttpClient khach = new() { BaseAddress = http.BaseAddress };
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Don.CacPhien["a"].MaTruyCap);
        foreach (string banh in new[] { "conHang", "anhHong" })
        {
            using var them = await khach.PostAsJsonAsync("/api/khach-hang/gio-hang/muc", new { MaBanh = Don.Banh.CacMaBanh[banh], SoLuong = 1 });
            them.EnsureSuccessStatusCode();
        }

        var xem = (await khach.GetFromJsonAsync<PhanHoiXemTruocDatBanh>("/api/khach-hang/dat-banh/xem-truoc"))!;
        using var dat = await khach.PostAsJsonAsync("/api/khach-hang/dat-banh", new
        {
            xem.MaXacNhan,
            NguoiNhan = "Người nhận <b>thử</b>",
            SoDienThoaiNhan = "0900000000",
            DiaChiDayDu = "Địa chỉ snapshot giao thử",
            GhiChu = "Giữ nguyên hộp <script>window.maDoc=1</script>"
        });
        dat.EnsureSuccessStatusCode();
        var don = (await dat.Content.ReadFromJsonAsync<PhanHoiDonDaDat>())!;
        int maLan = (int)Don.Sql("""
            UPDATE dbo.DON_HANG SET trang_thai_don=N'DANG_GIAO' WHERE don_hang_id=@don;
            INSERT dbo.LICH_SU_DON(don_hang_id,trang_thai_tu,trang_thai_den,thoi_diem_chuyen,nguoi_thuc_hien_fk,ghi_chu)
                VALUES(@don,N'CHO_XAC_NHAN',N'DANG_GIAO',SYSUTCDATETIME(),NULL,N'Tiền điều kiện kiểm tra UC-09.');
            INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,ly_do_that_bai,thoi_diem_ban_giao,thoi_diem_ket_qua)
                OUTPUT INSERTED.lan_giao_id VALUES(@don,@giao,1,N'DANG_GIAO',NULL,SYSUTCDATETIME(),NULL);
            """, ("@don", don.MaDonHang), ("@giao", CacNguoiGiao[nguoiGiao]))!;
        return (don, maLan);
    }

    /// <summary>Chụp đủ lần giao, phiếu thu và lịch sử bên cạnh đơn/tồn/giỏ để kiểm tra rollback.</summary>
    public string DauVet()
    {
        return Don.DauVet() + (string)Don.Sql("""
            DECLARE @cac_don TABLE(id INT);
            INSERT @cac_don SELECT d.don_hang_id FROM dbo.DON_HANG d
                JOIN dbo.KHACH_HANG k ON k.khach_hang_id=d.khach_hang_id JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
                WHERE a.ten_dang_nhap IN (@a,@b);
            SELECT (SELECT l.* FROM dbo.LAN_GIAO l WHERE l.don_hang_id IN (SELECT id FROM @cac_don)
                    ORDER BY l.lan_giao_id FOR JSON PATH) AS lan,
                (SELECT p.* FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
                    WHERE l.don_hang_id IN (SELECT id FROM @cac_don) ORDER BY p.phieu_thu_id FOR JSON PATH) AS phieu,
                (SELECT s.* FROM dbo.LICH_SU_DON s WHERE s.don_hang_id IN (SELECT id FROM @cac_don)
                    ORDER BY s.lich_su_don_id FOR JSON PATH) AS lich_su FOR JSON PATH,WITHOUT_ARRAY_WRAPPER;
            """, ("@a", Don.TienTo + "a"), ("@b", Don.TienTo + "b"))!;
    }

    /// <summary>Dọn phiếu/lần giao của chính fixture trước khi dùng lại phần dọn đơn đã có.</summary>
    public void LamSachTinhHuong()
    {
        Don.Sql("""
            DECLARE @cac_don TABLE(id INT);
            INSERT @cac_don SELECT d.don_hang_id FROM dbo.DON_HANG d
                JOIN dbo.KHACH_HANG k ON k.khach_hang_id=d.khach_hang_id JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=k.tai_khoan_id
                WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE p FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
                WHERE l.don_hang_id IN (SELECT id FROM @cac_don);
            DELETE FROM dbo.LAN_GIAO WHERE don_hang_id IN (SELECT id FROM @cac_don);
            """, ("@a", Don.TienTo + "a"), ("@b", Don.TienTo + "b"));
        if (Don.Banh.CacMaBanh.Count > 0)
        {
            Don.LamSachTinhHuong();
        }
    }

    /// <summary>Luôn dọn bản ghi tạm theo thứ tự FK, giữ nguyên người dùng và dữ liệu đã nhập.</summary>
    public void DonDuLieu()
    {
        LamSachTinhHuong();
        Don.DonDuLieu();
        Don.Sql("""
            DELETE n FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
                WHERE a.ten_dang_nhap IN (@a,@b);
            DELETE dbo.TAI_KHOAN WHERE ten_dang_nhap IN (@a,@b);
            """, ("@a", Don.TienTo + "gh_a"), ("@b", Don.TienTo + "gh_b"));
    }
}
