using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC09_KetQuaGiaoHang;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.UC12_BaoCaoThongKe;

/// <summary>Kiểm tra đúng UC-12, dùng đơn/phiếu tạm và API cổng riêng.</summary>
internal static class KiemThuBaoCao
{
    private static readonly DateTime tuNgay = new(2040, 2, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime denNgay = tuNgay.AddDays(1).AddTicks(-1);
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);
    private static int soYeuCau;

    /// <summary>Mở API riêng, chuẩn bị fixture và luôn dọn theo khóa ngoại.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuGiaoHang duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        bool daBatDauTaoDuLieu = false;
        try
        {
            await mayChu.KhoiDongAsync();
            daBatDauTaoDuLieu = true;
            await duLieu.TaoAsync(mayChu.KhachHttp);
            duLieu.Don.Sql("""
                INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
                VALUES(@ten,@bam,N'ADMIN',N'ACTIVE',SYSUTCDATETIME());
                DECLARE @tk INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
                VALUES(@tk,N'Admin báo cáo thử',N'ADMIN',@sdt,N'ACTIVE');
                """, ("@ten", duLieu.Don.TienTo + "admin"),
                ("@bam", new PasswordHasher<object>().HashPassword(new object(), duLieu.Don.MatKhau)),
                ("@sdt", "04" + Random.Shared.NextInt64(10000000, 99999999)));
            var admin = (await Gui(mayChu.KhachHttp, "POST", "/api/dang-nhap", null,
                new { TenDangNhap = duLieu.Don.TienTo + "admin", duLieu.Don.MatKhau })).Deserialize<PhanHoiDangNhap>(json)!;
            var (don, maLan) = await duLieu.TaoPhanCongAsync(mayChu.KhachHttp);
            await Gui(mayChu.KhachHttp, "POST", $"/api/nguoi-giao-hang/lan-giao/{maLan}/thanh-cong", duLieu.CacPhien["a"],
                new { SoTienThu = don.TongCOD, DaGiaoVaThuTien = true }, 204);
            TaoDuLieuBaoCao(duLieu, don.MaDonHang, maLan);
            if (thamSo.Contains("--desktop"))
            {
                await KiemTraDesktop(mayChu, admin);
            }
            else
            {
                await KiemTraApi(mayChu.KhachHttp, duLieu, admin, don.TongCOD, don.MaDon);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-12; ngày thu, chống trùng, lịch sử bánh và dữ liệu chỉ đọc.");
            }
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            Console.Error.WriteLine(loi.StackTrace);
            return 1;
        }
        finally
        {
            if (daBatDauTaoDuLieu)
            {
                duLieu.DonDuLieu();
                duLieu.Don.Sql("""
                    DELETE n FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id WHERE a.ten_dang_nhap=@ten;
                    DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten;
                    """, ("@ten", duLieu.Don.TienTo + "admin"));
            }
        }
    }

    /// <summary>Tạo các nhánh báo cáo trên riêng dữ liệu thử, không sửa dữ liệu người dùng.</summary>
    private static void TaoDuLieuBaoCao(DuLieuGiaoHang duLieu, int maDon, int maLan)
    {
        duLieu.Don.Sql("""
            UPDATE dbo.DON_HANG SET created_at=@truoc WHERE don_hang_id=@don;
            UPDATE dbo.LAN_GIAO SET thoi_diem_ban_giao=@truoc,thoi_diem_ket_qua=@thu WHERE lan_giao_id=@lan;
            UPDATE dbo.PHIEU_THU_COD SET thoi_diem_thu=@thu WHERE lan_giao_id=@lan;
            UPDATE dbo.BANH SET trang_thai_ban=N'TAM_NGUNG',don_gia_hien_hanh=999.99 WHERE banh_id=@banh;
            INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,thoi_diem_ban_giao,thoi_diem_ket_qua)
                VALUES(@don,@giao,2,N'THANH_CONG',@sau,@sau);
            INSERT dbo.PHIEU_THU_COD(lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan)
                SELECT CONVERT(INT,SCOPE_IDENTITY()),tong_cod,@sau,@giao FROM dbo.DON_HANG WHERE don_hang_id=@don;
            """, ("@don", maDon), ("@lan", maLan), ("@truoc", tuNgay.AddDays(-1)), ("@thu", tuNgay),
            ("@sau", tuNgay.AddDays(1)), ("@banh", duLieu.Don.Banh.CacMaBanh["conHang"]), ("@giao", duLieu.CacNguoiGiao["a"]));
        int thuTu = 0;
        foreach (string trangThai in new[] { "CHO_XAC_NHAN", "DA_XAC_NHAN", "DANG_LAM", "DANG_GIAO",
            "GIAO_THAT_BAI", "HOAN_THANH", "DA_HUY", "TU_CHOI" })
        {
            // Tám đơn trong kỳ có mỗi trạng thái một đơn; phiếu ở các nhánh sai không được tính.
            duLieu.Don.Sql("""
                INSERT dbo.DON_HANG(ma_don,khach_hang_id,trang_thai_don,nguoi_nhan,so_dien_thoai_nhan,
                    dia_chi_giao_snapshot,phi_giao_hang,tong_cod,created_at)
                SELECT @ma,khach_hang_id,@trang,N'Báo cáo thử',N'0900000000',N'Địa chỉ thử',25000,25300.75,@ngay
                    FROM dbo.DON_HANG WHERE don_hang_id=@goc;
                DECLARE @don INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.CHI_TIET_DON VALUES(@don,@banh,N'Bánh snapshot',100.25,3,300.75);
                INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,thoi_diem_ban_giao,thoi_diem_ket_qua)
                    VALUES(@don,@giao,1,N'THANH_CONG',@ngay,@ngay);
                DECLARE @lan INT=CONVERT(INT,SCOPE_IDENTITY());
                INSERT dbo.PHIEU_THU_COD(lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan)
                    VALUES(@lan,CASE WHEN @trang=N'HOAN_THANH' THEN 25300.74 ELSE 25300.75 END,@ngay,@giao);
                """, ("@ma", duLieu.Don.TienTo + "bc" + thuTu++), ("@trang", trangThai),
                // Helper fixture suy luận DateTime thành DATETIME; dùng ISO để giữ đủ DATETIME2(7) ở biên ngày.
                ("@ngay", denNgay.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", System.Globalization.CultureInfo.InvariantCulture)),
                ("@goc", maDon), ("@banh", duLieu.Don.Banh.CacMaBanh["conHang"]), ("@giao", duLieu.CacNguoiGiao["a"]));
        }
    }

    /// <summary>Kiểm tra quyền, biên ngày, ngày tạo khác ngày thu, phiếu trùng và tiền snapshot.</summary>
    private static async Task KiemTraApi(HttpClient http, DuLieuGiaoHang duLieu, PhanHoiDangNhap admin, decimal tongCOD, string maDon)
    {
        string ngay = DuongDan(tuNgay, denNgay);
        await Gui(http, "GET", ngay, null, null, 401);
        await Gui(http, "GET", ngay, duLieu.Don.CacPhien["a"], null, 403);
        await Gui(http, "GET", ngay, duLieu.CacPhien["a"], null, 403);
        await Gui(http, "GET", "/api/admin/bao-cao", admin, null, 400);
        await Gui(http, "GET", DuongDan(denNgay, tuNgay), admin, null, 400);
        await Gui(http, "GET", ngay + "&SoKetQua=0", admin, null, 400);
        string truoc = duLieu.DauVet();
        var ketQua = (await Gui(http, "GET", ngay, admin)).Deserialize<PhanHoiBaoCao>(json)!;
        BaoDam(ketQua.TongDonTaoTrongKy == 8 && ketQua.DonTheoTrangThai.Count == 8
            && ketQua.DonTheoTrangThai.Values.All(so => so == 1), "Phải đếm đủ tám trạng thái theo ngày tạo, gồm biên cuối ngày.");
        BaoDam(ketQua.SoDonDaThuCOD == 1 && ketQua.DoanhThuThucThu == tongCOD && ketQua.TongSoBanhDaBan == 2,
            "Chỉ tính một đơn hoàn thành thu đủ trong kỳ, dù tạo trước kỳ.");
        BaoDam(ketQua.BanhBanChay.Count == 2 && ketQua.BanhBanChay.Any(b => b.MaBanh == duLieu.Don.Banh.CacMaBanh["conHang"])
            && ketQua.BanhBanChay.Sum(b => b.DoanhSoBanh) == tongCOD - 25000,
            "Bánh ngừng bán vẫn xuất hiện; doanh số phải giữ giá đặt, không gồm phí giao.");
        var gioiHan = (await Gui(http, "GET", ngay + "&SoKetQua=1", admin)).Deserialize<PhanHoiBaoCao>(json)!;
        BaoDam(gioiHan.BanhBanChay.Count == 1 && gioiHan.TongSoBanhDaBan == 2, "Giới hạn xếp hạng không được giảm tổng bánh đã bán.");
        var dungLucThu = (await Gui(http, "GET", DuongDan(tuNgay, tuNgay), admin)).Deserialize<PhanHoiBaoCao>(json)!;
        BaoDam(dungLucThu.DoanhThuThucThu == tongCOD && dungLucThu.TongDonTaoTrongKy == 0, "Mốc thu đầu ngày phải được tính đúng.");
        var truocKy = (await Gui(http, "GET", DuongDan(tuNgay.AddDays(-1), tuNgay.AddTicks(-1)), admin)).Deserialize<PhanHoiBaoCao>(json)!;
        BaoDam(truocKy.TongDonTaoTrongKy == 1 && truocKy.DoanhThuThucThu == 0, "Ngày tạo trước kỳ không phải ngày phát sinh doanh thu.");
        var sauKy = (await Gui(http, "GET", DuongDan(tuNgay.AddDays(1), tuNgay.AddDays(2)), admin)).Deserialize<PhanHoiBaoCao>(json)!;
        BaoDam(sauKy.DoanhThuThucThu == 0 && sauKy.SoDonDaThuCOD == 0 && sauKy.BanhBanChay.Count == 0,
            "Phiếu trùng trên lần giao khác không được tính lại vào kỳ sau.");
        var rong = (await Gui(http, "GET", DuongDan(tuNgay.AddYears(-1), denNgay.AddYears(-1)), admin)).Deserialize<PhanHoiBaoCao>(json)!;
        BaoDam(rong.DonTheoTrangThai.Values.All(so => so == 0) && rong.DoanhThuThucThu == 0 && rong.TongSoBanhDaBan == 0,
            "Kỳ trống phải trả 0 và danh sách bánh rỗng.");
        var doiSoat = await Gui(http, "GET", "/api/doi-soat-cod?TuKhoa=" + Uri.EscapeDataString(maDon), admin);
        BaoDam(doiSoat.GetArrayLength() == 1, "Truy vấn COD dùng chung UC-10 phải loại cùng phiếu trùng.");
        BaoDam(truoc == duLieu.DauVet(), "Báo cáo không được thay dữ liệu đơn, phiếu, lịch sử hoặc tồn.");
        BaoDam((int)duLieu.Don.Sql("SELECT COUNT(*) FROM dbo.NHAT_KY_QUAN_TRI WHERE tai_khoan_admin_id=@ma", ("@ma", admin.MaTaiKhoan))! == 0,
            "Báo cáo chỉ đọc không được phát sinh nhật ký thay đổi dữ liệu.");
        duLieu.Don.Sql("UPDATE dbo.TAI_KHOAN SET trang_thai=N'LOCKED' WHERE tai_khoan_id=@ma", ("@ma", admin.MaTaiKhoan));
        await Gui(http, "GET", ngay, admin, null, 403);
    }

    /// <summary>Tạo URL chứa UTC với đầy đủ bảy chữ số lẻ, gồm cả biên cuối ngày.</summary>
    private static string DuongDan(DateTime tu, DateTime den)
    {
        return "/api/admin/bao-cao?TuNgay=" + Uri.EscapeDataString(tu.ToString("O")) + "&DenNgay=" + Uri.EscapeDataString(den.ToString("O"));
    }

    /// <summary>Gửi token theo từng yêu cầu, chỉ in mã lỗi khi sai kết quả.</summary>
    private static async Task<JsonElement> Gui(HttpClient http, string phuongThuc, string duongDan,
        PhanHoiDangNhap? phien, object? duLieu = null, int mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null) yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        using var phanHoi = await http.SendAsync(yeuCau);
        soYeuCau++;
        BaoDam((int)phanHoi.StatusCode == mongDoi, $"{phuongThuc} {duongDan}: cần {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        return mongDoi == 200 ? await phanHoi.Content.ReadFromJsonAsync<JsonElement>() : default;
    }

    /// <summary>Chạy đúng màn hình báo cáo với API/fixture đang sống.</summary>
    private static async Task KiemTraDesktop(MayChuApiKiemThu mayChu, PhanHoiDangNhap admin)
    {
        ProcessStartInfo thongTin = new("dotnet")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(Path.GetFullPath("FrontEnd/Desktop/obj/KiemTraUC12/LoViSong.Desktop.dll"));
        thongTin.ArgumentList.Add("--kiem-tra-bao-cao");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_PHIEN_ADMIN"] = JsonSerializer.Serialize(admin);
        using var tienTrinh = Process.Start(thongTin)!;
        var ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
        var loi = tienTrinh.StandardError.ReadToEndAsync();
        await tienTrinh.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra Windows Forms UC-12 không đạt.");
    }

    /// <summary>Dừng đúng trường hợp có sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
