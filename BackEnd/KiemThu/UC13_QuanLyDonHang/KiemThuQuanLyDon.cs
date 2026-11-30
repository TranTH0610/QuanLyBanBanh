using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using LoViSong.API.Configuration;
using LoViSong.BLL.NhanVien.UC13_QuanLyDonHang;
using LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Responses.NhanVien.UC13_QuanLyDonHang;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC13_QuanLyDonHang;

/// <summary>Chỉ kiểm tra năm luồng UC-13 và điểm nối khách/giao hàng/tồn bị ảnh hưởng.</summary>
internal static class KiemThuQuanLyDon
{
    private const string DuongDan = "/api/nhan-vien/don-hang";
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);
    private static int soYeuCau;

    /// <summary>Mở API cổng riêng và luôn dọn dữ liệu của đúng lần chạy.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        DuLieuQuanLyDon duLieu = new(mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!);
        bool daTao = false;
        try
        {
            await mayChu.KhoiDongAsync();
            daTao = true;
            await duLieu.TaoAsync(mayChu.KhachHttp);
            if (thamSo.Contains("--web"))
            {
                await KiemTraWeb(mayChu, duLieu);
            }
            else
            {
                await KiemTraApi(mayChu, duLieu);
                await KiemTraRollback(mayChu, duLieu);
                Console.WriteLine($"ĐẠT: {soYeuCau} yêu cầu HTTP UC-13, cạnh tranh và rollback SQL thật.");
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
            if (daTao) duLieu.DonDuLieu();
        }
    }

    /// <summary>Kiểm tra quyền, tiếp nhận, chuẩn bị, giao lại, ghi chú và trả bánh kiểm kê từng loại.</summary>
    private static async Task KiemTraApi(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu)
    {
        var http = mayChu.KhachHttp;
        var nv = duLieu.CacNhanVien["nv1"];
        var nv2 = duLieu.CacNhanVien["nv2"];
        var giao = duLieu.GiaoHang.CacPhien["a"];
        var giao2 = duLieu.GiaoHang.CacPhien["b"];
        int maGiao = duLieu.GiaoHang.CacNguoiGiao["a"];
        int maGiao2 = duLieu.GiaoHang.CacNguoiGiao["b"];
        await Gui(http, "GET", DuongDan, null, null, 401);
        await Gui(http, "GET", DuongDan, duLieu.GiaoHang.Don.CacPhien["a"], null, 403);
        await Gui(http, "GET", DuongDan, giao, null, 403);
        var cauHinh = CauHinhDangNhap.DocTu(mayChu.CauHinh);
        var tokenAdmin = new JwtSecurityToken(cauHinh.NoiPhatHanh, cauHinh.NoiSuDung,
            new[] { new Claim("sub", nv.MaTaiKhoan.ToString()), new Claim("role", "ADMIN") },
            DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddMinutes(1),
            new SigningCredentials(cauHinh.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));
        await Gui(http, "GET", DuongDan, new PhanHoiDangNhap { MaTruyCap = new JwtSecurityTokenHandler().WriteToken(tokenAdmin) }, null, 403);
        await Gui(http, "GET", DuongDan + "?trangThai=SAI", nv, null, 400);
        await Gui(http, "GET", DuongDan + "/0", nv, null, 400);
        await Gui(http, "GET", DuongDan + "/2147483647", nv, null, 404);
        BaoDam((await Gui(http, "GET", DuongDan + "?tuKhoa=" + duLieu.GiaoHang.Don.TienTo, nv)).GetArrayLength() == 0,
            "Không khớp phải trả danh sách trống.");
        var don = await duLieu.TaoDonAsync(http);
        var danhSach = await Gui(http, "GET", DuongDan + "?tuKhoa=" + don.MaDon, nv);
        BaoDam(danhSach.GetArrayLength() == 1 && danhSach[0].GetProperty("donHang").GetProperty("trangThaiDon").GetString() == "CHO_XAC_NHAN",
            "Mặc định phải lấy đơn chờ và snapshot chi tiết thật.");
        var chiTiet = await Doc(http, nv, don.MaDonHang);
        BaoDam(chiTiet.DonHang.GhiChu == don.GhiChu && chiTiet.DonHang.CacMuc.Count == 2, "Giữ nguyên snapshot/ghi chú gốc.");
        string truoc = duLieu.DauVet();
        await Gui(http, "POST", Don(don, "chuan-bi"), nv, null, 409);
        await Gui(http, "POST", Don(don, "quyet-dinh"), nv, new { DongY = false, LyDo = " " }, 400);
        BaoDam(truoc == duLieu.DauVet(), "Sai trạng thái/thiếu lý do không được thay dữ liệu.");
        var tonTruoc = duLieu.LayTon();
        await Gui(http, "POST", Don(don, "quyet-dinh"), nv, new { DongY = true }, 204);
        BaoDam(TonBangNhau(tonTruoc, duLieu.LayTon()), "Xác nhận không được giữ/trừ tồn lần hai.");
        await Gui(http, "POST", Don(don, "quyet-dinh"), nv2, new { DongY = true }, 409);
        await Gui(http, "POST", Don(don, "chuan-bi"), nv, null, 204);
        await Gui(http, "POST", Don(don, "chuan-bi"), nv, null, 409);
        await Gui(http, "POST", Don(don, "ban-giao"), nv, new { MaNguoiGiaoHang = maGiao, DaBanGiaoThucTe = false }, 400);
        await Gui(http, "POST", Don(don, "ban-giao"), nv, new { MaNguoiGiaoHang = duLieu.MaNhanVien["nv1"], DaBanGiaoThucTe = true }, 409);
        duLieu.GiaoHang.Don.Sql("UPDATE dbo.NHAN_VIEN SET trang_thai=N'INACTIVE' WHERE nhan_vien_id=@ma", ("@ma", maGiao));
        await Gui(http, "POST", Don(don, "ban-giao"), nv, new { MaNguoiGiaoHang = maGiao, DaBanGiaoThucTe = true }, 409);
        duLieu.GiaoHang.Don.Sql("UPDATE dbo.NHAN_VIEN SET trang_thai=N'ACTIVE' WHERE nhan_vien_id=@ma", ("@ma", maGiao));
        await Gui(http, "POST", Don(don, "ban-giao"), nv, new { MaNguoiGiaoHang = maGiao, DaBanGiaoThucTe = true }, 204);
        await Gui(http, "POST", Don(don, "ban-giao"), nv2, new { MaNguoiGiaoHang = maGiao2, DaBanGiaoThucTe = true }, 409);
        BaoDam(TonBangNhau(tonTruoc, duLieu.LayTon()), "Chuẩn bị/bàn giao không được chốt bán.");
        chiTiet = await Doc(http, nv, don.MaDonHang);
        int lanDau = chiTiet.CacLanGiao.Single().MaLanGiao;
        await Gui(http, "POST", $"/api/nguoi-giao-hang/lan-giao/{lanDau}/that-bai", giao,
            new { LyDo = "Khách hẹn lại <script>window.maDoc=1</script>" }, 204);
        await Gui(http, "POST", Don(don, "xu-ly-that-bai"), nv, new { PhuongAn = "CHO_XU_LY", GhiChu = "Đã liên hệ, khách hẹn ngày mai." }, 204);
        chiTiet = await Doc(http, nv, don.MaDonHang);
        BaoDam(chiTiet.DonHang.TrangThaiDon == "GIAO_THAT_BAI" && chiTiet.DonHang.GhiChu == don.GhiChu
            && chiTiet.LichSu[^1].TrangThaiTu == "GIAO_THAT_BAI" && chiTiet.LichSu[^1].TrangThaiDen == "GIAO_THAT_BAI",
            "Ghi hướng xử lý phải giữ trạng thái và ghi chú khách.");
        await Gui(http, "POST", Don(don, "xu-ly-that-bai"), nv, new { PhuongAn = "GIAO_LAI", GhiChu = "Giao lại", MaNguoiGiaoHang = maGiao2 }, 400);
        await Gui(http, "POST", Don(don, "xu-ly-that-bai"), nv,
            new { PhuongAn = "GIAO_LAI", GhiChu = "Giao lại đã xác minh", MaNguoiGiaoHang = maGiao2, DaBanGiaoThucTe = true }, 204);
        chiTiet = await Doc(http, nv, don.MaDonHang);
        BaoDam(chiTiet.CacLanGiao.Count == 2 && chiTiet.CacLanGiao[0].MaLanGiao == lanDau
            && chiTiet.CacLanGiao[0].KetQua == "THAT_BAI" && chiTiet.CacLanGiao[1].LanThu == 2,
            "Giao lại phải tạo lần mới và giữ lần cũ.");
        int lanHai = chiTiet.CacLanGiao[1].MaLanGiao;
        await Gui(http, "POST", $"/api/nguoi-giao-hang/lan-giao/{lanDau}/thanh-cong", giao,
            new { SoTienThu = don.TongCOD, DaGiaoVaThuTien = true }, 409);
        await Gui(http, "POST", $"/api/nguoi-giao-hang/lan-giao/{lanHai}/thanh-cong", giao2,
            new { SoTienThu = don.TongCOD, DaGiaoVaThuTien = true }, 204);
        await Gui(http, "POST", Don(don, "xu-ly-that-bai"), nv, new { PhuongAn = "CHO_XU_LY", GhiChu = "Không được sửa đơn hoàn tất" }, 409);

        var tuChoi = await duLieu.TaoDonAsync(http);
        var truocTuChoi = duLieu.LayTon();
        var haiLan = await Task.WhenAll(
            Gui(http, "POST", Don(tuChoi, "quyet-dinh"), nv, new { DongY = false, LyDo = "Không đáp ứng được" }, null),
            Gui(http, "POST", Don(tuChoi, "quyet-dinh"), nv2, new { DongY = false, LyDo = "Không đáp ứng được" }, null));
        BaoDam(haiLan.Select(phanHoi => phanHoi.GetInt32()).Order().SequenceEqual(new[] { 204, 409 }), "Hai lần từ chối chỉ một lần hoàn giữ.");
        foreach (var muc in tuChoi.CacMuc)
        {
            BaoDam(duLieu.LayTon()[muc.MaBanh] == (truocTuChoi[muc.MaBanh].HienCo, truocTuChoi[muc.MaBanh].DangGiu - muc.SoLuong),
                "Từ chối phải hoàn giữ đúng một lần, không tăng hiện có.");
        }
        BaoDam((await Doc(http, nv, tuChoi.MaDonHang)).DonHang.TrangThaiDon == "TU_CHOI", "Từ chối dùng TU_CHOI đã chốt.");
        var khachXem = await Gui(http, "GET", "/api/khach-hang/don-hang/" + tuChoi.MaDon, duLieu.GiaoHang.Don.CacPhien["a"]);
        BaoDam(khachXem.GetProperty("donHang").GetProperty("trangThaiDon").GetString() == "TU_CHOI", "Khách phải thấy trạng thái từ chối thật.");

        var tra = await TaoDonThatBai(http, duLieu, 3);
        var yeuCauTra = YeuCauTraBanh(tra, false);
        truoc = duLieu.DauVet();
        await Gui(http, "POST", Don(tra, "xu-ly-that-bai"), nv, yeuCauTra, 400);
        yeuCauTra.DaNhanVaKiemTraBanh = true;
        yeuCauTra.CacLoaiBanh[0].SoLuongHu = 4;
        await Gui(http, "POST", Don(tra, "xu-ly-that-bai"), nv, yeuCauTra, 400);
        yeuCauTra.CacLoaiBanh[0].SoLuongHu = 1;
        int maGoc = yeuCauTra.CacLoaiBanh[1].MaBanh;
        yeuCauTra.CacLoaiBanh[1].MaBanh = yeuCauTra.CacLoaiBanh[0].MaBanh;
        await Gui(http, "POST", Don(tra, "xu-ly-that-bai"), nv, yeuCauTra, 400);
        yeuCauTra.CacLoaiBanh[1].MaBanh = maGoc;
        BaoDam(truoc == duLieu.DauVet(), "Kiểm kê sai không được đổi đơn/tồn/lịch sử.");
        var truocTra = duLieu.LayTon();
        await Gui(http, "POST", Don(tra, "xu-ly-that-bai"), nv, yeuCauTra, 204);
        var sauTra = duLieu.LayTon();
        foreach (var muc in tra.CacMuc)
        {
            int soHu = yeuCauTra.CacLoaiBanh.Single(banh => banh.MaBanh == muc.MaBanh).SoLuongHu;
            BaoDam(sauTra[muc.MaBanh] == (truocTra[muc.MaBanh].HienCo - soHu, truocTra[muc.MaBanh].DangGiu - muc.SoLuong),
                "Trả bánh phải giải phóng giữ, chỉ giảm hiện có phần hư.");
        }
        BaoDam((await Doc(http, nv, tra.MaDonHang)).DonHang.TrangThaiDon == "DA_HUY", "Đã nhận/kiểm tra bánh mới được hủy.");
        truoc = duLieu.DauVet();
        await Gui(http, "POST", Don(tra, "xu-ly-that-bai"), nv, yeuCauTra, 409);
        BaoDam(truoc == duLieu.DauVet(), "Không hoàn tồn/loại bánh hư hai lần.");

        var canhTranh = await duLieu.TaoDonAsync(http);
        var tranh = await Task.WhenAll(
            Gui(http, "POST", Don(canhTranh, "quyet-dinh"), nv, new { DongY = true }, null),
            Gui(http, "POST", "/api/khach-hang/don-hang/" + canhTranh.MaDon + "/huy", duLieu.GiaoHang.Don.CacPhien["a"],
                new { LyDo = "Khách tự hủy" }, null));
        BaoDam(tranh.Select(phanHoi => phanHoi.GetInt32()).Order().SequenceEqual(new[] { 204, 409 }), "Xác nhận và khách hủy đồng thời chỉ một bên thành công.");
        duLieu.GiaoHang.Don.Sql("UPDATE dbo.TAI_KHOAN SET trang_thai=N'LOCKED' WHERE tai_khoan_id=@ma", ("@ma", nv.MaTaiKhoan));
        await Gui(http, "GET", DuongDan, nv, null, 403);
        duLieu.GiaoHang.Don.Sql("UPDATE dbo.TAI_KHOAN SET trang_thai=N'ACTIVE' WHERE tai_khoan_id=@ma", ("@ma", nv.MaTaiKhoan));
    }

    /// <summary>Chuẩn bị đơn thất bại hoàn toàn qua UC-13 → UC-09 để kiểm tra tích hợp thật.</summary>
    internal static async Task<PhanHoiDonDaDat> TaoDonThatBai(HttpClient http, DuLieuQuanLyDon duLieu, int soLuong = 1)
    {
        var nv = duLieu.CacNhanVien["nv1"];
        var don = await duLieu.TaoDonAsync(http, soLuong);
        await Gui(http, "POST", Don(don, "quyet-dinh"), nv, new { DongY = true }, 204);
        await Gui(http, "POST", Don(don, "chuan-bi"), nv, null, 204);
        await Gui(http, "POST", Don(don, "ban-giao"), nv,
            new { MaNguoiGiaoHang = duLieu.GiaoHang.CacNguoiGiao["a"], DaBanGiaoThucTe = true }, 204);
        int maLan = (await Doc(http, nv, don.MaDonHang)).CacLanGiao.Single().MaLanGiao;
        await Gui(http, "POST", $"/api/nguoi-giao-hang/lan-giao/{maLan}/that-bai", duLieu.GiaoHang.CacPhien["a"],
            new { LyDo = "Khách chưa nhận <b>thử</b>" }, 204);
        return don;
    }

    /// <summary>Tạo kiểm kê một phần hư của loại đầu, loại còn lại nguyên vẹn.</summary>
    private static YeuCauXuLyGiaoThatBai YeuCauTraBanh(PhanHoiDonDaDat don, bool daNhan)
    {
        return new YeuCauXuLyGiaoThatBai
        {
            PhuongAn = "TRA_BANH", GhiChu = "Đã kiểm kê bánh trả về", DaNhanVaKiemTraBanh = daNhan,
            CacLoaiBanh = don.CacMuc.Select((muc, viTri) => new SoLuongBanhHu { MaBanh = muc.MaBanh, SoLuongHu = viTri == 0 ? 1 : 0 }).ToList()
        };
    }

    /// <summary>Chèn lỗi sau lịch sử và sau nhật ký tồn trên SQL thật, so toàn bộ dấu vết.</summary>
    private static async Task KiemTraRollback(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu)
    {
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
        dichVu.ThemDichVuDoiSoatCOD();
        dichVu.ThemDichVuQuanLyNhanVien();
        dichVu.ThemDichVuQuanLyDon();
        dichVu.AddScoped<KhoXuLyGayLoi>();
        dichVu.AddScoped<IKhoLichSuDon>(nguon => nguon.GetRequiredService<KhoXuLyGayLoi>());
        dichVu.AddScoped<IKhoNhatKyTon>(nguon => nguon.GetRequiredService<KhoXuLyGayLoi>());
        using var nguon = dichVu.BuildServiceProvider();
        var don = await duLieu.TaoDonAsync(mayChu.KhachHttp);
        using (var phamVi = nguon.CreateScope())
        {
            var kho = phamVi.ServiceProvider.GetRequiredService<KhoXuLyGayLoi>();
            kho.LoiSauLichSu = true;
            var xuLy = phamVi.ServiceProvider.GetRequiredService<DichVuQuanLyDon>();
            string truoc = duLieu.DauVet();
            bool daLoi = false;
            try { xuLy.QuyetDinh(duLieu.CacNhanVien["nv1"].MaTaiKhoan, don.MaDonHang, new YeuCauQuyetDinhDon { DongY = false, LyDo = "Thử rollback" }); }
            catch (InvalidOperationException) { daLoi = true; }
            BaoDam(daLoi && truoc == duLieu.DauVet(), "Lỗi lịch sử phải rollback từ chối và hoàn lượng giữ.");
        }
        await Gui(mayChu.KhachHttp, "POST", Don(don, "quyet-dinh"), duLieu.CacNhanVien["nv1"], new { DongY = true }, 204);
        await Gui(mayChu.KhachHttp, "POST", Don(don, "chuan-bi"), duLieu.CacNhanVien["nv1"], null, 204);
        using (var phamVi = nguon.CreateScope())
        {
            phamVi.ServiceProvider.GetRequiredService<KhoXuLyGayLoi>().LoiSauLichSu = true;
            string truoc = duLieu.DauVet();
            bool daLoi = false;
            try { phamVi.ServiceProvider.GetRequiredService<DichVuQuanLyDon>().BanGiao(duLieu.CacNhanVien["nv1"].MaTaiKhoan, don.MaDonHang,
                new YeuCauBanGiaoDon { MaNguoiGiaoHang = duLieu.GiaoHang.CacNguoiGiao["a"], DaBanGiaoThucTe = true }); }
            catch (InvalidOperationException) { daLoi = true; }
            BaoDam(daLoi && truoc == duLieu.DauVet(), "Lỗi lịch sử phải rollback cả lần giao mới và trạng thái bàn giao.");
        }
        var thatBai = await TaoDonThatBai(mayChu.KhachHttp, duLieu, 2);
        using (var phamVi = nguon.CreateScope())
        {
            phamVi.ServiceProvider.GetRequiredService<KhoXuLyGayLoi>().LoiSauSoNhatKyTon = 2;
            string truoc = duLieu.DauVet();
            bool daLoi = false;
            try { phamVi.ServiceProvider.GetRequiredService<DichVuQuanLyDon>().XuLyThatBai(duLieu.CacNhanVien["nv1"].MaTaiKhoan, thatBai.MaDonHang, YeuCauTraBanh(thatBai, true)); }
            catch (InvalidOperationException) { daLoi = true; }
            BaoDam(daLoi && truoc == duLieu.DauVet(), "Lỗi nhật ký tồn thứ hai phải rollback hủy, hoàn giữ, loại hư và nhật ký đầu.");
        }
    }

    /// <summary>Đọc chi tiết DTO thật để đối chiếu trạng thái và các lần giao.</summary>
    private static async Task<PhanHoiDonNhanVien> Doc(HttpClient http, PhanHoiDangNhap nv, int maDon)
    {
        return (await Gui(http, "GET", DuongDan + "/" + maDon, nv)).Deserialize<PhanHoiDonNhanVien>(json)!;
    }

    /// <summary>Tạo đường dẫn thao tác cho đơn đang kiểm tra.</summary>
    private static string Don(PhanHoiDonDaDat don, string thaoTac)
    {
        return DuongDan + "/" + don.MaDonHang + "/" + thaoTac;
    }

    /// <summary>So hai tập tồn theo mã bánh.</summary>
    private static bool TonBangNhau(Dictionary<int, (int HienCo, int DangGiu)> truoc, Dictionary<int, (int HienCo, int DangGiu)> sau)
    {
        return truoc.Count == sau.Count && truoc.All(muc => sau.GetValueOrDefault(muc.Key) == muc.Value);
    }

    /// <summary>Gửi HTTP độc lập; không in token/mật khẩu. Mã mong đợi null dùng cho cạnh tranh.</summary>
    private static async Task<JsonElement> Gui(HttpClient http, string phuongThuc, string duongDan, PhanHoiDangNhap? phien,
        object? duLieu = null, int? mongDoi = 200)
    {
        using HttpRequestMessage yeuCau = new(new HttpMethod(phuongThuc), duongDan);
        if (phien is not null) yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        using var phanHoi = await http.SendAsync(yeuCau);
        Interlocked.Increment(ref soYeuCau);
        int ma = (int)phanHoi.StatusCode;
        if (!mongDoi.HasValue) return JsonSerializer.SerializeToElement(ma);
        BaoDam(ma == mongDoi, $"{phuongThuc} {duongDan}: cần {mongDoi}, nhận {ma}.");
        return ma == 200 ? await phanHoi.Content.ReadFromJsonAsync<JsonElement>() : default;
    }

    /// <summary>Chuẩn bị đơn chờ/đơn thất bại riêng cho kiểm tra Web rồi dọn cùng fixture.</summary>
    private static async Task KiemTraWeb(MayChuApiKiemThu mayChu, DuLieuQuanLyDon duLieu)
    {
        var cho = await duLieu.TaoDonAsync(mayChu.KhachHttp);
        var choLoi = await duLieu.TaoDonAsync(mayChu.KhachHttp);
        var thatBai = await TaoDonThatBai(mayChu.KhachHttp, duLieu, 2);
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC13_QuanLyDonHang/KiemTraQuanLyDon.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = mayChu.DiaChiApi.ToString();
        thongTin.Environment["LOVISONG_TEN_NV"] = duLieu.GiaoHang.Don.TienTo + "nv1";
        thongTin.Environment["LOVISONG_MAT_KHAU_THU"] = duLieu.GiaoHang.Don.MatKhau;
        thongTin.Environment["LOVISONG_DON_CHO"] = cho.MaDonHang.ToString();
        thongTin.Environment["LOVISONG_DON_LOI"] = choLoi.MaDonHang.ToString();
        thongTin.Environment["LOVISONG_TOKEN_NV2"] = duLieu.CacNhanVien["nv2"].MaTruyCap;
        thongTin.Environment["LOVISONG_DON_THAT_BAI"] = thatBai.MaDonHang.ToString();
        thongTin.Environment["LOVISONG_MA_GIAO"] = duLieu.GiaoHang.CacNguoiGiao["a"].ToString();
        using var tienTrinh = Process.Start(thongTin)!;
        var ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
        var loi = tienTrinh.StandardError.ReadToEndAsync();
        await tienTrinh.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra Web UC-13 không đạt.");
    }

    /// <summary>Dừng đúng trường hợp có sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
