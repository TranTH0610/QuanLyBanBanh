using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.NguoiGiaoHang.UC09_KetQuaGiaoHang;
using LoViSong.Contracts.Responses.NguoiGiaoHang.UC09_KetQuaGiaoHang;
using LoViSong.Contracts.Responses.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC09_KetQuaGiaoHang;

/// <summary>Chỉ kiểm tra UC-09, điểm nối đơn/tồn/phiếu thu/lịch sử và dữ liệu thử do chính lần chạy tạo.</summary>
internal static class KiemThuGiaoHang
{
    private const string DuongDan = "/api/nguoi-giao-hang/lan-giao";
    private static int soYeuCau;

    /// <summary>Mở API cổng riêng và luôn dọn fixture, không khởi động lại API của người dùng.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuGiaoHang duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        try
        {
            await mayChu.KhoiDongAsync();
            await duLieu.TaoAsync(mayChu.KhachHttp);
            if (thamSo.Contains("--web"))
            {
                await KiemTraWeb(mayChu, duLieu);
            }
            else
            {
                await KiemTraApi(mayChu, duLieu);
                await KiemTraSequenceVaRollback(mayChu, duLieu);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-09, kiểm tra sequence và rollback SQL thật.");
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

    /// <summary>Kiểm tra quyền, thu đúng tiền, chốt một lần, giữ tồn khi thất bại, cạnh tranh và dữ liệu sai.</summary>
    private static async Task KiemTraApi(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu)
    {
        HttpClient http = mayChu.KhachHttp;
        string a = duLieu.CacPhien["a"].MaTruyCap;
        string b = duLieu.CacPhien["b"].MaTruyCap;
        await Gui<JsonElement>(http, "GET", "", null, null, 401);
        await Gui<JsonElement>(http, "GET", "", duLieu.Don.CacPhien["a"].MaTruyCap, null, 403);
        CauHinhDangNhap cauHinh = CauHinhDangNhap.DocTu(mayChu.CauHinh);
        foreach (string vaiTro in new[] { "ADMIN", "NHAN_VIEN" })
        {
            JwtSecurityToken token = new(cauHinh.NoiPhatHanh, cauHinh.NoiSuDung,
                new[] { new Claim("sub", "1"), new Claim("role", vaiTro) }, DateTime.UtcNow.AddSeconds(-1),
                DateTime.UtcNow.AddMinutes(1), new SigningCredentials(cauHinh.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));
            await Gui<JsonElement>(http, "GET", "", new JwtSecurityTokenHandler().WriteToken(token), null, 403);
        }

        BaoDam((await Gui<List<PhanHoiLanGiao>>(http, "GET", "", b)).DuLieu!.Count == 0, "Chưa có phân công phải trả danh sách trống.");
        duLieu.Don.Sql("UPDATE dbo.NHAN_VIEN SET trang_thai=N'INACTIVE' WHERE nhan_vien_id=@nguoi", ("@nguoi", duLieu.CacNguoiGiao["a"]));
        await Gui<JsonElement>(http, "GET", "", a, null, 403);
        duLieu.Don.Sql("UPDATE dbo.NHAN_VIEN SET trang_thai=N'ACTIVE',loai_nhan_vien=N'CUA_HANG' WHERE nhan_vien_id=@nguoi",
            ("@nguoi", duLieu.CacNguoiGiao["a"]));
        await Gui<JsonElement>(http, "GET", "", a, null, 403);
        duLieu.Don.Sql("UPDATE dbo.NHAN_VIEN SET loai_nhan_vien=N'GIAO_HANG' WHERE nhan_vien_id=@nguoi", ("@nguoi", duLieu.CacNguoiGiao["a"]));

        var (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        string truoc = duLieu.DauVet();
        var danhSach = (await Gui<List<PhanHoiLanGiao>>(http, "GET", "", a)).DuLieu!;
        BaoDam(danhSach.Count == 1 && danhSach[0].MaLanGiao == maLan && danhSach[0].DonHang.MaDon == don.MaDon,
            "Chỉ trả đúng đơn được phân công.");
        var chiTiet = (await Gui<PhanHoiLanGiao>(http, "GET", "/" + maLan, a)).DuLieu!;
        BaoDam(chiTiet.DonHang.CacMuc.Count == 2 && chiTiet.DonHang.DiaChiGiaoLucDat == don.DiaChiGiaoLucDat
            && truoc == duLieu.DauVet(), "Xem phân công không sửa dữ liệu và phải giữ snapshot.");
        await Gui<JsonElement>(http, "GET", "/" + maLan, b, null, 404);
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", b, ThanhCong(don.TongCOD), 404);
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/that-bai", b, new { LyDo = "Sai chủ" }, 404);
        await Gui<JsonElement>(http, "GET", "/2147483647", a, null, 404);
        await Gui<JsonElement>(http, "GET", "/0", a, null, 400);
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, new { DaGiaoVaThuTien = true }, 400);
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, new { SoTienThu = don.TongCOD, DaGiaoVaThuTien = false }, 400);
        foreach (decimal tien in new[] { -1m, don.TongCOD - 1, don.TongCOD + 1, don.TongCOD + 0.001m })
        {
            await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(tien), 400);
        }
        BaoDam(truoc == duLieu.DauVet(), "Sai quyền/sai tiền/chưa xác nhận không được đổi lần giao, đơn, tồn, COD.");

        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), 204);
        BaoDam(TrangThai(duLieu, don.MaDonHang) == "HOAN_THANH" && DemPhieu(duLieu, don.MaDonHang) == 1,
            "Thành công phải có một phiếu thu và đơn hoàn thành.");
        BaoDam((decimal)duLieu.Don.Sql("SELECT so_tien_thu FROM dbo.PHIEU_THU_COD WHERE lan_giao_id=@lan", ("@lan", maLan))! == don.TongCOD,
            "Phiếu thu phải khớp COD.");
        KiemTraTonDaChot(duLieu);
        BaoDam((int)duLieu.Don.Sql("SELECT nguoi_giao_xac_nhan FROM dbo.PHIEU_THU_COD WHERE lan_giao_id=@lan", ("@lan", maLan))!
            == duLieu.CacNguoiGiao["a"], "Không dùng mã người giao tự gán trong body.");
        chiTiet = (await Gui<PhanHoiLanGiao>(http, "GET", "/" + maLan, a)).DuLieu!;
        BaoDam(chiTiet.SoTienDaThu == don.TongCOD && !chiTiet.ChoPhepCapNhat, "Không cho cập nhật kết quả đã ghi.");
        using (HttpRequestMessage yeuCau = new(HttpMethod.Get, "/api/khach-hang/don-hang/" + don.MaDon))
        {
            yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", duLieu.Don.CacPhien["a"].MaTruyCap);
            using var phanHoi = await http.SendAsync(yeuCau);
            phanHoi.EnsureSuccessStatusCode();
            var theoDoi = (await phanHoi.Content.ReadFromJsonAsync<PhanHoiTheoDoiDon>())!;
            BaoDam(theoDoi.DonHang.TrangThaiDon == "HOAN_THANH" && theoDoi.LichSu.Last().TrangThaiDen == "HOAN_THANH",
                "UC-08 phải đọc được trạng thái/lịch sử thật do UC-09 cập nhật.");
        }
        string daHoanThanh = duLieu.DauVet();
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), 409);
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/that-bai", a, new { LyDo = "Không đổi kết quả" }, 409);
        BaoDam(daHoanThanh == duLieu.DauVet(), "Gửi lặp không tạo thêm tiền hoặc chốt thêm tồn.");

        duLieu.LamSachTinhHuong();
        (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        truoc = duLieu.DauVet();
        foreach (string lyDo in new[] { " ", new string('x', 256) })
        {
            await Gui<JsonElement>(http, "POST", "/" + maLan + "/that-bai", a, new { LyDo = lyDo }, 400);
        }
        BaoDam(truoc == duLieu.DauVet(), "Lý do sai không được ghi dữ liệu.");
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/that-bai", a, new { LyDo = "Không liên hệ được <script>window.maDoc=1</script>" }, 204);
        BaoDam(TrangThai(duLieu, don.MaDonHang) == "GIAO_THAT_BAI" && DemPhieu(duLieu, don.MaDonHang) == 0,
            "Thất bại không tạo phiếu thu.");
        BaoDam((int)duLieu.Don.Sql("SELECT so_luong_hien_co FROM dbo.TON_BANH WHERE banh_id=@banh", ("@banh", duLieu.Don.Banh.CacMaBanh["conHang"]))! == 8
            && (int)duLieu.Don.Sql("SELECT so_luong_dang_giu FROM dbo.TON_BANH WHERE banh_id=@banh", ("@banh", duLieu.Don.Banh.CacMaBanh["conHang"]))! == 4,
            "Giao thất bại phải giữ nguyên hiện có/đang giữ để UC-13 xử lý.");

        duLieu.LamSachTinhHuong();
        (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        var dongThoi = await Task.WhenAll(
            Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), null),
            Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), null));
        BaoDam(dongThoi.Select(muc => muc.Ma).Order().SequenceEqual(new[] { 204, 409 }) && DemPhieu(duLieu, don.MaDonHang) == 1,
            "Hai xác nhận đồng thời chỉ một lệnh được hoàn thành.");
        KiemTraTonDaChot(duLieu);

        duLieu.LamSachTinhHuong();
        (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        var tranhKetQua = await Task.WhenAll(
            Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), null),
            Gui<JsonElement>(http, "POST", "/" + maLan + "/that-bai", a, new { LyDo = "Thử cạnh tranh kết quả" }, null));
        BaoDam(tranhKetQua.Select(muc => muc.Ma).Order().SequenceEqual(new[] { 204, 409 }), "Thành công/thất bại đồng thời chỉ được chọn một kết quả.");
        BaoDam(DemPhieu(duLieu, don.MaDonHang) == (TrangThai(duLieu, don.MaDonHang) == "HOAN_THANH" ? 1 : 0),
            "Kết quả cuối phải khớp phiếu thu.");

        duLieu.LamSachTinhHuong();
        (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        duLieu.Don.Sql("UPDATE dbo.DON_HANG SET trang_thai_don=N'DA_XAC_NHAN' WHERE don_hang_id=@don", ("@don", don.MaDonHang));
        truoc = duLieu.DauVet();
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), 409);
        BaoDam(truoc == duLieu.DauVet(), "Đơn không đang giao phải giữ nguyên dữ liệu.");
        duLieu.Don.Sql("""
            UPDATE dbo.DON_HANG SET trang_thai_don=N'DANG_GIAO' WHERE don_hang_id=@don;
            INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,thoi_diem_ban_giao)
                VALUES(@don,@giao,2,N'DANG_GIAO',SYSUTCDATETIME());
            """, ("@don", don.MaDonHang), ("@giao", duLieu.CacNguoiGiao["b"]));
        truoc = duLieu.DauVet();
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), 409);
        BaoDam(truoc == duLieu.DauVet(), "Phân công cũ không được xử lý khi đã có lần giao mới hơn.");

        duLieu.LamSachTinhHuong();
        (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        int lanMoi = (int)duLieu.Don.Sql("""
            UPDATE dbo.LAN_GIAO SET ket_qua_lan_giao=N'THANH_CONG',thoi_diem_ket_qua=SYSUTCDATETIME() WHERE lan_giao_id=@lan;
            INSERT dbo.PHIEU_THU_COD(lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan)
                VALUES(@lan,@tien,SYSUTCDATETIME(),@giao);
            INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,thoi_diem_ban_giao)
                OUTPUT INSERTED.lan_giao_id VALUES(@don,@giao,2,N'DANG_GIAO',SYSUTCDATETIME());
            """, ("@lan", maLan), ("@don", don.MaDonHang), ("@tien", don.TongCOD), ("@giao", duLieu.CacNguoiGiao["a"]))!;
        truoc = duLieu.DauVet();
        await Gui<JsonElement>(http, "POST", "/" + lanMoi + "/thanh-cong", a, ThanhCong(don.TongCOD), 409);
        await Gui<JsonElement>(http, "POST", "/" + lanMoi + "/that-bai", a, new { LyDo = "Không đổi đơn đã thu ở lần trước" }, 409);
        BaoDam(truoc == duLieu.DauVet() && DemPhieu(duLieu, don.MaDonHang) == 1,
            "Đã có phiếu ở lần giao khác thì không thu lại hoặc chuyển thất bại; mọi ghi trung gian phải rollback.");

        duLieu.LamSachTinhHuong();
        (don, maLan) = await duLieu.TaoPhanCongAsync(http);
        duLieu.Don.Sql("UPDATE dbo.TON_BANH SET so_luong_dang_giu=0 WHERE banh_id=@banh", ("@banh", duLieu.Don.Banh.CacMaBanh["anhHong"]));
        truoc = duLieu.DauVet();
        await Gui<JsonElement>(http, "POST", "/" + maLan + "/thanh-cong", a, ThanhCong(don.TongCOD), 409);
        BaoDam(truoc == duLieu.DauVet(), "Lỗi chốt bánh thứ hai phải rollback lần giao/phiếu/đơn/bánh đầu/lịch sử.");
    }

    /// <summary>Đối chiếu đúng ba thứ tự sequence và chèn lỗi sau khi đã ghi lịch sử thật.</summary>
    private static async Task KiemTraSequenceVaRollback(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu)
    {
        duLieu.LamSachTinhHuong();
        var (don, maLan) = await duLieu.TaoPhanCongAsync(mayChu.KhachHttp);
        ServiceCollection dichVu = new();
        dichVu.AddLogging();
        dichVu.AddDatabaseServices(mayChu.CauHinh);
        dichVu.ThemDichVuDangNhap(mayChu.CauHinh);
        dichVu.ThemDichVuDangKy();
        dichVu.ThemDichVuXemBanh();
        dichVu.ThemDichVuGioHang();
        dichVu.ThemDichVuDatBanh(mayChu.CauHinh);
        dichVu.ThemDichVuTheoDoiVaHuyDon();
        dichVu.ThemDichVuKetQuaGiaoHang();
        dichVu.AddScoped<KhoGiaoTheoDoi>();
        dichVu.AddScoped<IKhoLanGiao>(nguon => nguon.GetRequiredService<KhoGiaoTheoDoi>());
        dichVu.AddScoped<IKhoDonHang>(nguon => nguon.GetRequiredService<KhoGiaoTheoDoi>());
        dichVu.AddScoped<IKhoPhieuThuCOD>(nguon => nguon.GetRequiredService<KhoGiaoTheoDoi>());
        dichVu.AddScoped<IKhoTonBanh>(nguon => nguon.GetRequiredService<KhoGiaoTheoDoi>());
        dichVu.AddScoped<IKhoLichSuDon>(nguon => nguon.GetRequiredService<KhoGiaoTheoDoi>());
        using ServiceProvider nguon = dichVu.BuildServiceProvider();
        int maTaiKhoan = duLieu.CacPhien["a"].MaTaiKhoan;
        string truoc = duLieu.DauVet();
        using (var phamVi = nguon.CreateScope())
        {
            var kho = phamVi.ServiceProvider.GetRequiredService<KhoGiaoTheoDoi>();
            var xuLy = phamVi.ServiceProvider.GetRequiredService<DichVuKetQuaGiaoHang>();
            xuLy.XemDanhSach(maTaiKhoan);
            BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "LayPhanCong", "TimDon" }), "UC-09.1 phải đọc phân công trước đơn.");
            kho.CacLoiGoi.Clear();
            kho.LoiSauLichSu = true;
            bool daLoi = false;
            try
            {
                xuLy.XacNhanThanhCong(maTaiKhoan, maLan, don.TongCOD, true);
            }
            catch (InvalidOperationException)
            {
                daLoi = true;
            }
            BaoDam(daLoi && truoc == duLieu.DauVet(), "Lỗi sau lịch sử phải rollback toàn bộ kết quả/tiền/tồn.");
            BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimLan", "TimDon", "TimPhieu", "LanThanhCong", "TaoPhieu", "HoanThanh", "ChotBan", "ChotBan", "LichSu" }),
                "UC-09.2 sai thứ tự thông điệp.");
            kho.CacLoiGoi.Clear();
            daLoi = false;
            try
            {
                xuLy.BaoThatBai(maTaiKhoan, maLan, "Thử rollback thất bại");
            }
            catch (InvalidOperationException)
            {
                daLoi = true;
            }
            BaoDam(daLoi && truoc == duLieu.DauVet(), "Lỗi lịch sử của nhánh thất bại cũng phải rollback kết quả/đơn.");
            BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimLan", "TimDon", "LanThatBai", "DonThatBai", "LichSu" }),
                "Nhánh rollback UC-09.3 phải đúng thứ tự sequence.");
        }

        using (var phamVi = nguon.CreateScope())
        {
            var kho = phamVi.ServiceProvider.GetRequiredService<KhoGiaoTheoDoi>();
            phamVi.ServiceProvider.GetRequiredService<DichVuKetQuaGiaoHang>().BaoThatBai(maTaiKhoan, maLan, "Thử sequence thất bại");
            BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimLan", "TimDon", "LanThatBai", "DonThatBai", "LichSu" }), "UC-09.3 sai thứ tự thông điệp.");
        }
    }

    /// <summary>Nội dung xác nhận hợp lệ; không nhận chủ phiên từ client.</summary>
    private static object ThanhCong(decimal soTien)
    {
        return new { SoTienThu = soTien, DaGiaoVaThuTien = true, MaNguoiGiaoXacNhan = -1, TongCOD = 1 };
    }

    /// <summary>Đọc trạng thái để kiểm chứng kết quả lưu thực tế.</summary>
    private static string TrangThai(DuLieuGiaoHang duLieu, int maDon)
    {
        return (string)duLieu.Don.Sql("SELECT trang_thai_don FROM dbo.DON_HANG WHERE don_hang_id=@don", ("@don", maDon))!;
    }

    /// <summary>Đếm phiếu trên toàn bộ lần giao của đơn, không chỉ lần hiện tại.</summary>
    private static int DemPhieu(DuLieuGiaoHang duLieu, int maDon)
    {
        return (int)duLieu.Don.Sql("SELECT COUNT(*) FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id WHERE l.don_hang_id=@don", ("@don", maDon))!;
    }

    /// <summary>Chốt đúng một bánh mỗi loại, không chốt lại lượng giữ có sẵn trước đơn thử.</summary>
    private static void KiemTraTonDaChot(DuLieuGiaoHang duLieu)
    {
        BaoDam((int)duLieu.Don.Sql("SELECT so_luong_hien_co FROM dbo.TON_BANH WHERE banh_id=@banh", ("@banh", duLieu.Don.Banh.CacMaBanh["conHang"]))! == 7
            && (int)duLieu.Don.Sql("SELECT so_luong_dang_giu FROM dbo.TON_BANH WHERE banh_id=@banh", ("@banh", duLieu.Don.Banh.CacMaBanh["conHang"]))! == 3,
            "Phải giảm cả hiện có và đang giữ đúng một lần.");
    }

    /// <summary>Gửi API với phiên riêng, kiểm tra mã và chỉ đọc body thành công.</summary>
    private static async Task<(int Ma, T? DuLieu)> Gui<T>(HttpClient http, string phuongThuc, string duongDan,
        string? phien, object? duLieu = null, int? mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), DuongDan + duongDan);
        if (phien is not null)
        {
            yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien);
        }
        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }

        using HttpResponseMessage phanHoi = await http.SendAsync(yeuCau);
        Interlocked.Increment(ref soYeuCau);
        int ma = (int)phanHoi.StatusCode;
        BaoDam(!mongDoi.HasValue || ma == mongDoi, $"{phuongThuc} {duongDan}: mong {mongDoi}, nhận {ma}.");
        if (ma >= 400 || ma == 204)
        {
            return (ma, default);
        }

        BaoDam(phanHoi.Headers.CacheControl?.NoStore == true, "Không cache phân công/thông tin nhận hàng.");
        return (ma, await phanHoi.Content.ReadFromJsonAsync<T>());
    }

    /// <summary>Chạy Web với hai lần giao tạm; không dùng giaohang01 hoặc các đơn mẫu của người dùng.</summary>
    private static async Task KiemTraWeb(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu)
    {
        var thuNhat = await duLieu.TaoPhanCongAsync(mayChu.KhachHttp);
        var thuHai = await duLieu.TaoPhanCongAsync(mayChu.KhachHttp);
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC09_KetQuaGiaoHang/KiemTraGiaoHang.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_KHACH_THU"] = duLieu.Don.TienTo;
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.Don.MatKhau;
        thongTin.Environment["LOVISONG_LAN_THANH_CONG"] = thuNhat.MaLan.ToString();
        thongTin.Environment["LOVISONG_LAN_THAT_BAI"] = thuHai.MaLan.ToString();
        thongTin.Environment["LOVISONG_TONG_COD"] = thuNhat.Don.TongCOD.ToString(System.Globalization.CultureInfo.InvariantCulture);
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web UC-09 không đạt.");
    }

    /// <summary>Dừng ở điều kiện không đạt, không in token/mật khẩu hoặc cấu hình SQL.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
