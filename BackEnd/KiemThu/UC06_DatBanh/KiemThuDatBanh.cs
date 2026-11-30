using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Requests.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC06_DatBanh;

/// <summary>Chỉ kiểm tra UC-06/06.1 và các điểm nối giỏ, hồ sơ, tồn có liên quan.</summary>
internal static class KiemThuDatBanh
{
    private const string DuongDan = "/api/khach-hang/dat-banh";
    private static int soYeuCau;

    /// <summary>Dùng cổng/khách/bánh tạm, luôn dọn đơn trước khi dọn bánh theo khóa ngoại.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuDatBanh duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        try
        {
            await mayChu.KhoiDongAsync();
            await duLieu.TaoAsync(mayChu.KhachHttp);
            if (thamSo.Contains("--web"))
            {
                await KiemTraWebAsync(mayChu.DiaChiApi, duLieu);
            }
            else
            {
                await KiemTraApiAsync(mayChu, duLieu);
                await KiemTraRollbackVaSequenceAsync(mayChu, duLieu);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-06; cạnh tranh, snapshot, chống lặp, thứ tự và rollback SQL.");
            }
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " + (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            return 1;
        }
        finally
        {
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Kiểm tra giá/phí thật, từ chối sai dữ liệu, tính nguyên tử và hai khách mua cùng lượng cuối.</summary>
    private static async Task KiemTraApiAsync(MayChuApiKiemThu mayChu, DuLieuDatBanh duLieu)
    {
        HttpClient khach = mayChu.KhachHttp;
        string a = duLieu.CacPhien["a"].MaTruyCap;
        string b = duLieu.CacPhien["b"].MaTruyCap;
        int ma = duLieu.Banh.CacMaBanh["conHang"];
        int khac = duLieu.Banh.CacMaBanh["anhHong"];
        await GuiAsync<PhanHoiXemTruocDatBanh>(khach, "GET", "/xem-truoc", null, null, 401);
        CauHinhDangNhap cauHinh = CauHinhDangNhap.DocTu(mayChu.CauHinh);
        foreach (string vaiTro in new[] { "ADMIN", "NHAN_VIEN", "GIAO_HANG" })
        {
            JwtSecurityToken token = new(cauHinh.NoiPhatHanh, cauHinh.NoiSuDung,
                new[] { new Claim("sub", "1"), new Claim("role", vaiTro) }, DateTime.UtcNow.AddSeconds(-1),
                DateTime.UtcNow.AddMinutes(1), new SigningCredentials(cauHinh.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));
            await GuiAsync<PhanHoiXemTruocDatBanh>(khach, "GET", "/xem-truoc",
                new JwtSecurityTokenHandler().WriteToken(token), null, 403);
        }
        await GuiAsync<PhanHoiXemTruocDatBanh>(khach, "GET", "/xem-truoc", a, null, 409);

        await ThemAsync(khach, a, ma, 2);
        string truocXem = duLieu.DauVet();
        PhanHoiXemTruocDatBanh xem = await XemAsync(khach, a);
        BaoDam(xem.PhiGiaoHang == 25000 && xem.TongCOD == 815246.90m && truocXem == duLieu.DauVet(),
            "Xem trước phải tính giá thật/phí 25000 và không giữ tồn.");
        YeuCauDatBanh yc = TaoYeuCau(xem.MaXacNhan);
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, new
        {
            yc.MaXacNhan, yc.NguoiNhan, SoDienThoaiNhan = "sai", yc.DiaChiDayDu
        }, 400);
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(xem.MaXacNhan + "x"), 409);
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", b, yc, 409);
        BaoDam(truocXem == duLieu.DauVet(), "Dữ liệu sai/token giả/sai chủ không được thay tồn hoặc giỏ.");
        var giaMao = new
        {
            yc.MaXacNhan, yc.NguoiNhan, yc.SoDienThoaiNhan, yc.DiaChiDayDu, yc.GhiChu,
            PhiGiaoHang = 0, TongCOD = 1, MaKhachHang = 999999, VaiTro = "ADMIN"
        };
        var guiDongThoi = await Task.WhenAll(
            GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, giaMao, 201),
            GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, yc, 201));
        PhanHoiDonDaDat don = guiDongThoi[0].DuLieu!;
        BaoDam(guiDongThoi[1].DuLieu!.MaDon == don.MaDon,
            "Hai yêu cầu cùng mã xác nhận gửi đồng thời phải trả một đơn.");
        BaoDam(don.TrangThaiDon == "CHO_XAC_NHAN" && don.TongCOD == xem.TongCOD && don.PhiGiaoHang == 25000
            && don.CacMuc.Single().TenBanh == duLieu.Banh.TenBanhConHang,
            "Đơn phải dùng giá/phí/chủ sở hữu thật và snapshot đúng tên.");
        BaoDam((int)duLieu.Sql("SELECT so_luong_dang_giu FROM dbo.TON_BANH WHERE banh_id=@ma", ("@ma", ma))! == 5,
            "Phải tăng giữ từ 3 lên 5, không giảm tồn vật lý.");
        string sauDat = duLieu.DauVet();
        PhanHoiDonDaDat lap = (await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, yc, 201)).DuLieu!;
        BaoDam(lap.MaDon == don.MaDon && sauDat == duLieu.DauVet(), "Gửi lại không tạo đơn hoặc giữ tồn thêm.");
        YeuCauDatBanh doiNguoi = TaoYeuCau(xem.MaXacNhan);
        doiNguoi.NguoiNhan = "Người khác";
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, doiNguoi, 409);
        await GuiAsync<PhanHoiDonDaDat>(khach, "GET", "/ket-qua/" + don.MaDon, b, null, 404);
        duLieu.Sql("UPDATE dbo.BANH SET ten_banh=@ten,don_gia_hien_hanh=99999 WHERE banh_id=@ma",
            ("@ten", duLieu.Banh.TienTo + " Bánh đã sửa"), ("@ma", ma));
        PhanHoiDonDaDat snapshot = (await GuiAsync<PhanHoiDonDaDat>(khach, "GET", "/ket-qua/" + don.MaDon, a)).DuLieu!;
        BaoDam(snapshot.CacMuc.Single().TenBanh == don.CacMuc.Single().TenBanh
            && snapshot.CacMuc.Single().DonGia == 395123.45m && snapshot.NguoiNhan == yc.NguoiNhan,
            "Đổi bánh không được ghi đè snapshot đơn đã tạo.");

        duLieu.LamSachTinhHuong();
        await ThemAsync(khach, a, ma, 1);
        xem = await XemAsync(khach, a);
        duLieu.Sql("UPDATE dbo.BANH SET don_gia_hien_hanh=450000.25 WHERE banh_id=@ma", ("@ma", ma));
        string truocLoi = duLieu.DauVet();
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(xem.MaXacNhan), 409);
        BaoDam(truocLoi == duLieu.DauVet(), "Giá đổi phải yêu cầu xác nhận lại trước khi giữ bánh.");
        PhanHoiXemTruocDatBanh giaMoi = await XemAsync(khach, a);
        BaoDam(giaMoi.CacMuc.Single().DonGia == 450000.25m, "Xem lại phải lấy giá hiện hành mới.");
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(giaMoi.MaXacNhan), 201);

        duLieu.LamSachTinhHuong();
        await ThemAsync(khach, a, ma, 1);
        xem = await XemAsync(khach, a);
        await ThemAsync(khach, a, ma, 1);
        truocLoi = duLieu.DauVet();
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(xem.MaXacNhan), 409);
        BaoDam(truocLoi == duLieu.DauVet(), "Giỏ đổi lượng sau xem trước phải được xác nhận lại, không tự đặt lượng mới.");

        duLieu.LamSachTinhHuong();
        await ThemAsync(khach, a, ma, 1);
        await ThemAsync(khach, a, khac, 1);
        xem = await XemAsync(khach, a);
        duLieu.Sql("UPDATE dbo.TON_BANH SET so_luong_dang_giu=so_luong_hien_co WHERE banh_id=@ma", ("@ma", khac));
        truocLoi = duLieu.DauVet();
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(xem.MaXacNhan), 409);
        BaoDam(truocLoi == duLieu.DauVet(), "Một bánh thiếu thì không giữ một phần hoặc xóa giỏ.");

        duLieu.LamSachTinhHuong();
        await ThemAsync(khach, a, ma, 1);
        xem = await XemAsync(khach, a);
        duLieu.Banh.DoiTrangThaiBanh("conHang", "TAM_NGUNG");
        truocLoi = duLieu.DauVet();
        await GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(xem.MaXacNhan), 409);
        BaoDam(truocLoi == duLieu.DauVet(), "Bánh ngừng bán không được đặt hoặc giữ.");

        duLieu.LamSachTinhHuong();
        await ThemAsync(khach, a, ma, 4);
        await ThemAsync(khach, b, ma, 4);
        PhanHoiXemTruocDatBanh xemA = await XemAsync(khach, a);
        PhanHoiXemTruocDatBanh xemB = await XemAsync(khach, b);
        var tranh = await Task.WhenAll(
            GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", a, TaoYeuCau(xemA.MaXacNhan), null),
            GuiAsync<PhanHoiDonDaDat>(khach, "POST", "", b, TaoYeuCau(xemB.MaXacNhan), null));
        BaoDam(tranh.Count(kq => kq.Ma == 201) == 1 && tranh.Count(kq => kq.Ma == 409) == 1,
            "Hai khách tranh 5 bánh khả dụng: chỉ một đơn 4 bánh được thành công.");
        BaoDam((int)duLieu.Sql("SELECT so_luong_hien_co-so_luong_dang_giu FROM dbo.TON_BANH WHERE banh_id=@ma", ("@ma", ma))! == 1,
            "Cạnh tranh phải còn 1 khả dụng, không âm hoặc giữ hai lần.");
    }

    /// <summary>Chèn lỗi sau giữ tồn/tạo đơn/chi tiết đầu, chứng minh rollback SQL và thứ tự sequence thành công.</summary>
    private static async Task KiemTraRollbackVaSequenceAsync(MayChuApiKiemThu mayChu, DuLieuDatBanh duLieu)
    {
        duLieu.LamSachTinhHuong();
        string a = duLieu.CacPhien["a"].MaTruyCap;
        await ThemAsync(mayChu.KhachHttp, a, duLieu.Banh.CacMaBanh["conHang"], 1);
        await ThemAsync(mayChu.KhachHttp, a, duLieu.Banh.CacMaBanh["anhHong"], 1);
        PhanHoiXemTruocDatBanh xem = await XemAsync(mayChu.KhachHttp, a);
        ServiceCollection dichVu = new();
        dichVu.AddLogging();
        dichVu.AddDatabaseServices(mayChu.CauHinh);
        dichVu.ThemDichVuDangNhap(mayChu.CauHinh);
        dichVu.ThemDichVuDangKy();
        dichVu.ThemDichVuXemBanh();
        dichVu.ThemDichVuGioHang();
        dichVu.ThemDichVuDatBanh(mayChu.CauHinh);
        dichVu.AddScoped<KhoDatBanhTheoDoi>();
        dichVu.AddScoped<IKhoTonBanh>(nguon => nguon.GetRequiredService<KhoDatBanhTheoDoi>());
        dichVu.AddScoped<IKhoDonHang>(nguon => nguon.GetRequiredService<KhoDatBanhTheoDoi>());
        dichVu.AddScoped<IKhoChiTietDon>(nguon => nguon.GetRequiredService<KhoDatBanhTheoDoi>());
        using ServiceProvider nguon = dichVu.BuildServiceProvider();
        string truoc = duLieu.DauVet();
        using (IServiceScope phamVi = nguon.CreateScope())
        {
            KhoDatBanhTheoDoi kho = phamVi.ServiceProvider.GetRequiredService<KhoDatBanhTheoDoi>();
            kho.LoiChiTietThuHai = true;
            bool daLoi = false;
            try
            {
                phamVi.ServiceProvider.GetRequiredService<DichVuDatBanh>()
                    .DatBanh(duLieu.CacPhien["a"].MaTaiKhoan, TaoYeuCau(xem.MaXacNhan));
            }
            catch (InvalidOperationException)
            {
                daLoi = true;
            }
            BaoDam(daLoi && kho.CacLoiGoi.Contains("TaoDon")
                && kho.CacLoiGoi.Count(loi => loi == "TaoChiTiet") == 2 && truoc == duLieu.DauVet(),
                "Lỗi chi tiết thứ hai phải rollback tồn, đơn, chi tiết trước và giữ nguyên giỏ.");
        }

        using IServiceScope thanhCong = nguon.CreateScope();
        PhanHoiDonDaDat don = thanhCong.ServiceProvider.GetRequiredService<DichVuDatBanh>()
            .DatBanh(duLieu.CacPhien["a"].MaTaiKhoan, TaoYeuCau(xem.MaXacNhan));
        var loiGoi = thanhCong.ServiceProvider.GetRequiredService<KhoDatBanhTheoDoi>().CacLoiGoi;
        BaoDam(loiGoi.SequenceEqual(new[] { "DocTon", "DocTon", "GiuSoLuong", "GiuSoLuong", "TaoDon",
            "TaoChiTiet", "TaoChiTiet", "TinhTongCOD", "HoanTat" }), "Các lời gọi giữ/tạo/chi tiết/tổng phải đúng sequence.");
        BaoDam((int)duLieu.Sql("SELECT COUNT(*) FROM dbo.LICH_SU_DON WHERE don_hang_id=@don AND trang_thai_tu IS NULL AND trang_thai_den=N'CHO_XAC_NHAN'",
            ("@don", don.MaDonHang))! == 1, "Phải ghi một lịch sử khởi tạo cùng đơn.");
        BaoDam(don.CacMuc.Count == 2 && don.TongCOD == 815246.90m, "Tổng phải gồm đủ hai dòng và phí.");
    }

    /// <summary>Dữ liệu giao hợp lệ dùng riêng cho bộ kiểm tra.</summary>
    private static YeuCauDatBanh TaoYeuCau(string maXacNhan)
    {
        return new YeuCauDatBanh
        {
            MaXacNhan = maXacNhan, NguoiNhan = "Người nhận kiểm tra", SoDienThoaiNhan = "0900000000",
            DiaChiDayDu = "Địa chỉ giao của đơn thử", GhiChu = "Giao nguyên hộp"
        };
    }

    /// <summary>Thêm mục bằng API giỏ thật; không dùng localStorage hoặc ID bánh mẫu.</summary>
    private static async Task ThemAsync(HttpClient khach, string phien, int maBanh, int soLuong)
    {
        using HttpRequestMessage yc = new(HttpMethod.Post, "/api/khach-hang/gio-hang/muc");
        yc.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien);
        yc.Content = JsonContent.Create(new { MaBanh = maBanh, SoLuong = soLuong });
        using HttpResponseMessage ph = await khach.SendAsync(yc);
        BaoDam(ph.IsSuccessStatusCode, "Không chuẩn bị được mục giỏ thử.");
        Interlocked.Increment(ref soYeuCau);
    }

    /// <summary>Lấy xem trước cho giỏ hiện tại.</summary>
    private static async Task<PhanHoiXemTruocDatBanh> XemAsync(HttpClient khach, string phien)
    {
        return (await GuiAsync<PhanHoiXemTruocDatBanh>(khach, "GET", "/xem-truoc", phien)).DuLieu!;
    }

    /// <summary>Gửi yêu cầu với phiên riêng, chỉ đọc body thành công và không in dữ liệu nhạy cảm.</summary>
    private static async Task<(int Ma, T? DuLieu)> GuiAsync<T>(HttpClient khach, string phuongThuc,
        string duongDan, string? phien, object? duLieu = null, int? mongDoi = 200) where T : class
    {
        using HttpRequestMessage yc = new(new HttpMethod(phuongThuc), DuongDan + duongDan);
        if (phien is not null)
        {
            yc.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien);
        }
        if (duLieu is not null)
        {
            yc.Content = JsonContent.Create(duLieu);
        }
        using HttpResponseMessage ph = await khach.SendAsync(yc);
        int ma = (int)ph.StatusCode;
        BaoDam(!mongDoi.HasValue || ma == mongDoi, $"UC-06 {phuongThuc} {duongDan}: mong {mongDoi}, nhận {ma}.");
        Interlocked.Increment(ref soYeuCau);
        if (!ph.IsSuccessStatusCode)
        {
            return (ma, null);
        }
        BaoDam(ph.Headers.CacheControl?.NoStore == true, "Không cache xác nhận đặt đơn.");
        return (ma, await ph.Content.ReadFromJsonAsync<T>());
    }

    /// <summary>Chạy Web với hai tài khoản/bánh tạm đã chuẩn bị, luôn dọn sau khi trình duyệt đóng.</summary>
    private static async Task KiemTraWebAsync(Uri api, DuLieuDatBanh duLieu)
    {
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC06_DatBanh/KiemTraDatBanh.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = api.ToString();
        thongTin.Environment["LOVISONG_KHACH_THU"] = duLieu.TienTo;
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.MatKhau;
        thongTin.Environment["LOVISONG_CAC_BANH"] = JsonSerializer.Serialize(duLieu.Banh.CacMaBanh);
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web UC-06 không đạt.");
    }

    /// <summary>Dừng đúng tình huống thất bại, không ghi token, mật khẩu hoặc chuỗi kết nối.</summary>
    private static void BaoDam(bool dieuKien, string noiDung)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(noiDung);
        }
    }
}
