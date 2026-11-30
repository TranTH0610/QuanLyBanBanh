using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using LoViSong.API.Configuration;
using LoViSong.Contracts.Responses.KhachHang.UC03_ThongTinCaNhan;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.UC03_ThongTinCaNhan;

/// <summary>Kiểm tra đúng API hoặc Web của UC-03, không chạy lại toàn bộ các UC khác.</summary>
public static class KiemThuThongTinCaNhan
{
    private const string DuongDan = "/api/khach-hang/thong-tin-ca-nhan";
    private static int _soTruongHopDat;

    /// <summary>Chạy API trên cổng riêng từ DLL đang được tham chiếu và luôn dọn dữ liệu thử.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        string thuMucApi = Path.GetFullPath("BackEnd/API");
        IConfigurationRoot cauHinh = new ConfigurationBuilder()
            .SetBasePath(thuMucApi)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Local.json")
            .AddEnvironmentVariables()
            .Build();
        DuLieuKiemThu duLieu = new(
            cauHinh.GetConnectionString("QuanLyBanBanh")!, CauHinhDangNhap.DocTu(cauHinh));
        using Process api = TaoTienTrinhApi(thuMucApi, out Uri diaChiApi);
        bool daKhoiDong = false;

        try
        {
            api.Start();
            daKhoiDong = true;
            api.BeginOutputReadLine();
            api.BeginErrorReadLine();
            using HttpClient mayKhach = new() { BaseAddress = diaChiApi };
            await ChoApiAsync(mayKhach, api);
            await duLieu.TaoAsync(mayKhach);

            if (thamSo.Contains("--sequence"))
            {
                await KiemTraLuuChungAsync(mayKhach, duLieu, cauHinh.GetConnectionString("QuanLyBanBanh")!);
                Console.WriteLine($"ĐẠT: {_soTruongHopDat} yêu cầu API UC-03.2 và thứ tự/rollback giao dịch.");
            }
            else if (thamSo.Contains("--web"))
            {
                await KiemTraWebAsync(diaChiApi, duLieu);
            }
            else
            {
                await KiemTraApiAsync(mayKhach, duLieu);
                Console.WriteLine($"ĐẠT: {_soTruongHopDat} trường hợp API UC-03.");
            }

            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " +
                (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            return 1;
        }
        finally
        {
            if (daKhoiDong && !api.HasExited)
            {
                api.Kill(entireProcessTree: true);
                await api.WaitForExitAsync();
            }

            duLieu.DonDuLieu();
        }
    }

    /// <summary>Mở API từ kết quả build riêng, không chiếm cổng hoặc dừng API người dùng đang chạy.</summary>
    private static Process TaoTienTrinhApi(string thuMucApi, out Uri diaChiApi)
    {
        using TcpListener congTam = new(IPAddress.Loopback, 0);
        congTam.Start();
        diaChiApi = new Uri($"http://127.0.0.1:{((IPEndPoint)congTam.LocalEndpoint).Port}");
        ProcessStartInfo thongTin = new("dotnet")
        {
            WorkingDirectory = thuMucApi,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(typeof(LoViSong.API.Program).Assembly.Location);
        thongTin.Environment["ASPNETCORE_URLS"] = diaChiApi.ToString();
        return new Process { StartInfo = thongTin };
    }

    /// <summary>Chờ tối đa mười giây để API kiểm tra kết nối database thật thành công.</summary>
    private static async Task ChoApiAsync(HttpClient mayKhach, Process api)
    {
        for (int lanCho = 0; lanCho < 40; lanCho++)
        {
            if (api.HasExited)
            {
                throw new InvalidOperationException("API kiểm tra không khởi động được.");
            }

            try
            {
                using HttpResponseMessage phanHoi = await mayKhach.GetAsync("/health/database");
                if (phanHoi.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Chờ tiến trình mới mở cổng trong thời gian khởi động cho phép.
            }

            await Task.Delay(250);
        }

        throw new InvalidOperationException("API chưa sẵn sàng sau mười giây.");
    }

    /// <summary>Gửi một tình huống UC-03 và đối chiếu HTTP, chỉ đọc hồ sơ ở phản hồi thành công.</summary>
    private static async Task<PhanHoiThongTinCaNhan?> GuiAsync(
        HttpClient mayKhach, HttpMethod phuongThuc, string? maTruyCap,
        HttpStatusCode maMongDoi, object? duLieu = null, string? duongDan = null)
    {
        using HttpRequestMessage yeuCau = DuLieuKiemThu.TaoYeuCau(phuongThuc, duongDan ?? DuongDan, maTruyCap, duLieu);
        using HttpResponseMessage phanHoi = await mayKhach.SendAsync(yeuCau);
        BaoDam(phanHoi.StatusCode == maMongDoi,
            $"UC-03 {phuongThuc} mong đợi HTTP {(int)maMongDoi}, nhận {(int)phanHoi.StatusCode}.");
        Interlocked.Increment(ref _soTruongHopDat);
        if (phanHoi.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Created))
        {
            return null;
        }

        BaoDam(phanHoi.Headers.CacheControl?.NoStore == true, "Hồ sơ cá nhân không được lưu cache.");
        string noiDung = await phanHoi.Content.ReadAsStringAsync();
        BaoDam(!noiDung.Contains("matKhau", StringComparison.OrdinalIgnoreCase)
            && !noiDung.Contains("maTruyCap", StringComparison.OrdinalIgnoreCase),
            "Phản hồi hồ sơ không được lộ thông tin xác thực.");
        return await phanHoi.Content.ReadFromJsonAsync<PhanHoiThongTinCaNhan>();
    }

    /// <summary>Đối chiếu quyền, hồ sơ thật, liên hệ, địa chỉ, mặc định và snapshot đơn cũ.</summary>
    private static async Task KiemTraApiAsync(HttpClient mayKhach, DuLieuKiemThu duLieu)
    {
        await GuiAsync(mayKhach, HttpMethod.Get, null, HttpStatusCode.Unauthorized);
        foreach (string vaiTro in new[] { "ADMIN", "NHAN_VIEN", "GIAO_HANG" })
        {
            await GuiAsync(mayKhach, HttpMethod.Get, duLieu.TaoPhien(vaiTro), HttpStatusCode.Forbidden);
        }

        await GuiAsync(mayKhach, HttpMethod.Get, duLieu.TaoPhien("KHACH_HANG", hetHan: true), HttpStatusCode.Unauthorized);
        await GuiAsync(mayKhach, HttpMethod.Get, duLieu.TaoPhien("KHACH_HANG", saiChuKy: true), HttpStatusCode.Unauthorized);
        PhanHoiThongTinCaNhan hoSoA = (await GuiAsync(
            mayKhach, HttpMethod.Get, duLieu.MaTruyCapA, HttpStatusCode.OK))!;
        BaoDam(hoSoA.MaKhachHang == duLieu.MaKhachA && hoSoA.HoTen == "Khách kiểm tra A"
            && hoSoA.CacDiaChi.Count == 0, "Phải lấy hồ sơ thật của A, không phải khách hoặc địa chỉ mẫu.");

        PhanHoiThongTinCaNhan boQuaIdGia = (await GuiAsync(
            mayKhach, HttpMethod.Get, duLieu.MaTruyCapA, HttpStatusCode.OK,
            duongDan: DuongDan + "?maKhachHang=" + duLieu.MaKhachB))!;
        BaoDam(boQuaIdGia.MaKhachHang == duLieu.MaKhachA, "Không nhận mã khách từ query để thay chủ hồ sơ.");

        var lienHeMoi = new { HoTen = "  Khách A đã sửa  ", SoDienThoai = duLieu.DienThoaiA, Email = "  " };
        PhanHoiThongTinCaNhan daSua = (await GuiAsync(
            mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK, lienHeMoi))!;
        BaoDam(daSua.HoTen == "Khách A đã sửa" && daSua.Email is null, "Liên hệ phải được lưu và chuẩn hóa đúng.");
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK, lienHeMoi);
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.Conflict,
            new { HoTen = "Không được lưu", SoDienThoai = duLieu.DienThoaiB, Email = (string?)null });
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.Conflict,
            new { HoTen = "Không được lưu", SoDienThoai = duLieu.DienThoaiA, Email = duLieu.EmailB.ToUpperInvariant() });
        PhanHoiThongTinCaNhan sauLoi = (await GuiAsync(
            mayKhach, HttpMethod.Get, duLieu.MaTruyCapA, HttpStatusCode.OK))!;
        BaoDam(sauLoi.HoTen == "Khách A đã sửa" && sauLoi.Email is null, "Lỗi lưu phải giữ nguyên dữ liệu cũ.");

        foreach (object lienHeSai in new object[]
        {
            new { HoTen = " ", SoDienThoai = duLieu.DienThoaiA, Email = "" },
            new { HoTen = "Khách A", SoDienThoai = "sai", Email = "" },
            new { HoTen = "Khách A", SoDienThoai = duLieu.DienThoaiA, Email = "email_sai" },
            new { HoTen = new string('x', 101), SoDienThoai = duLieu.DienThoaiA, Email = "" }
        })
        {
            await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.BadRequest, lienHeSai);
        }

        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK, new
        {
            HoTen = "Chỉ sửa A", SoDienThoai = duLieu.DienThoaiA, Email = (string?)null,
            MaKhachHang = duLieu.MaKhachB, MaTaiKhoan = 999, VaiTro = "ADMIN", TrangThai = "BLOCKED"
        });
        PhanHoiThongTinCaNhan khachB = (await GuiAsync(
            mayKhach, HttpMethod.Get, duLieu.MaTruyCapB, HttpStatusCode.OK))!;
        BaoDam(khachB.HoTen == "Khách kiểm tra B" && khachB.MaKhachHang == duLieu.MaKhachB,
            "A không được sửa hoặc đọc thay hồ sơ B.");

        await KiemTraDiaChiAsync(mayKhach, duLieu);
        BaoDam(duLieu.SnapshotKhongDoi(), "Đổi liên hệ hoặc địa chỉ không được sửa snapshot đơn cũ.");
        _soTruongHopDat++;

        duLieu.DoiTrangThaiHoSo("BLOCKED");
        await GuiAsync(mayKhach, HttpMethod.Get, duLieu.MaTruyCapA, HttpStatusCode.Forbidden);
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.Forbidden, lienHeMoi);
        duLieu.DoiTrangThaiHoSo("NORMAL");
    }

    /// <summary>Kiểm tra tạo địa chỉ mới, sửa đúng chủ sở hữu và tính duy nhất của địa chỉ mặc định.</summary>
    private static async Task KiemTraDiaChiAsync(HttpClient mayKhach, DuLieuKiemThu duLieu)
    {
        // Tạo dữ liệu địa chỉ giả riêng cho từng yêu cầu kiểm tra.
        object TaoDiaChi(string noiDung, bool macDinh = false) => new
        {
            NguoiNhan = "Người nhận A", SoDienThoaiNhan = duLieu.DienThoaiA,
            DiaChiDayDu = noiDung, DatLamMacDinh = macDinh
        };

        PhanHoiThongTinCaNhan diaChiDau = (await GuiAsync(
            mayKhach, HttpMethod.Post, duLieu.MaTruyCapA, HttpStatusCode.Created,
            TaoDiaChi("Địa chỉ A thứ nhất"), DuongDan + "/dia-chi"))!;
        int maThuNhat = diaChiDau.CacDiaChi.Single().MaDiaChi;
        BaoDam(diaChiDau.CacDiaChi.Single().LaMacDinh, "Địa chỉ đầu tiên phải được đặt mặc định.");
        PhanHoiThongTinCaNhan haiDiaChi = (await GuiAsync(
            mayKhach, HttpMethod.Post, duLieu.MaTruyCapA, HttpStatusCode.Created,
            TaoDiaChi("Địa chỉ A thứ hai"), DuongDan + "/dia-chi"))!;
        int maThuHai = haiDiaChi.CacDiaChi.Single(x => x.MaDiaChi != maThuNhat).MaDiaChi;
        BaoDam(haiDiaChi.CacDiaChi.Count(x => x.LaMacDinh) == 1, "Thêm địa chỉ thường không được tạo hai mặc định.");

        PhanHoiThongTinCaNhan daDoiMacDinh = (await GuiAsync(
            mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK,
            TaoDiaChi("Địa chỉ A thứ hai đã sửa", true), DuongDan + "/dia-chi/" + maThuHai))!;
        BaoDam(daDoiMacDinh.CacDiaChi.Single(x => x.LaMacDinh).MaDiaChi == maThuHai,
            "Đặt mặc định phải bỏ cờ của địa chỉ cũ.");

        PhanHoiThongTinCaNhan diaChiB = (await GuiAsync(
            mayKhach, HttpMethod.Post, duLieu.MaTruyCapB, HttpStatusCode.Created,
            TaoDiaChi("Địa chỉ chỉ của B"), DuongDan + "/dia-chi"))!;
        int maDiaChiB = diaChiB.CacDiaChi.Single().MaDiaChi;
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.NotFound,
            TaoDiaChi("Không được lưu", true), DuongDan + "/dia-chi/" + maDiaChiB);
        PhanHoiThongTinCaNhan bKhongDoi = (await GuiAsync(
            mayKhach, HttpMethod.Get, duLieu.MaTruyCapB, HttpStatusCode.OK))!;
        BaoDam(bKhongDoi.CacDiaChi.Single().DiaChiDayDu == "Địa chỉ chỉ của B", "A không được sửa địa chỉ của B.");

        await GuiAsync(mayKhach, HttpMethod.Post, duLieu.MaTruyCapA, HttpStatusCode.BadRequest,
            TaoDiaChi(" "), DuongDan + "/dia-chi");
        await GuiAsync(mayKhach, HttpMethod.Post, duLieu.MaTruyCapA, HttpStatusCode.BadRequest,
            TaoDiaChi(new string('x', 301)), DuongDan + "/dia-chi");

        await Task.WhenAll(
            GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK,
                TaoDiaChi("Địa chỉ A một", true), DuongDan + "/dia-chi/" + maThuNhat),
            GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK,
                TaoDiaChi("Địa chỉ A hai", true), DuongDan + "/dia-chi/" + maThuHai));
        PhanHoiThongTinCaNhan sauCanhTranh = (await GuiAsync(
            mayKhach, HttpMethod.Get, duLieu.MaTruyCapA, HttpStatusCode.OK))!;
        BaoDam(sauCanhTranh.CacDiaChi.Count(x => x.LaMacDinh) == 1,
            "Hai yêu cầu cạnh tranh không được tạo hai địa chỉ mặc định.");
    }

    /// <summary>Chạy riêng form UC-03 bằng tài khoản tạm, không in mật khẩu hoặc mã truy cập.</summary>
    private static async Task KiemTraWebAsync(Uri diaChiApi, DuLieuKiemThu duLieu)
    {
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC03_ThongTinCaNhan/KiemTraThongTinCaNhan.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = diaChiApi.ToString();
        thongTin.Environment["LOVISONG_KIEM_THU_TEN_A"] = duLieu.TenA;
        thongTin.Environment["LOVISONG_KIEM_THU_TEN_B"] = duLieu.TenB;
        thongTin.Environment["LOVISONG_KIEM_THU_MAT_KHAU"] = duLieu.MatKhau;
        thongTin.Environment["LOVISONG_KIEM_THU_DIEN_THOAI_A"] = duLieu.DienThoaiA;
        thongTin.Environment["LOVISONG_KIEM_THU_DIEN_THOAI_B"] = duLieu.DienThoaiB;
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web UC-03 không đạt.");
        BaoDam(duLieu.SnapshotKhongDoi(), "Thao tác Web không được sửa snapshot đơn cũ.");
    }

    /// <summary>Chỉ kiểm tra phần lưu chung vừa sửa: quyền sở hữu, dữ liệu lồng nhau và rollback bước ghi thứ hai.</summary>
    private static async Task KiemTraLuuChungAsync(HttpClient mayKhach, DuLieuKiemThu duLieu, string ketNoi)
    {
        var diaChiBanDau = new
        {
            NguoiNhan = "Người nhận ban đầu", SoDienThoaiNhan = duLieu.DienThoaiA,
            DiaChiDayDu = "Địa chỉ trước lưu chung", DatLamMacDinh = true
        };
        PhanHoiThongTinCaNhan hoSo = (await GuiAsync(mayKhach, HttpMethod.Post, duLieu.MaTruyCapA,
            HttpStatusCode.Created, diaChiBanDau, DuongDan + "/dia-chi"))!;
        int maDiaChi = hoSo.CacDiaChi.Single().MaDiaChi;
        var luuChung = new
        {
            HoTen = "Khách lưu chung", SoDienThoai = duLieu.DienThoaiA, Email = (string?)null,
            DiaChi = new
            {
                MaDiaChi = maDiaChi, NguoiNhan = "Người nhận mới", SoDienThoaiNhan = duLieu.DienThoaiA,
                DiaChiDayDu = "Địa chỉ lưu cùng liên hệ", DatLamMacDinh = true
            }
        };
        PhanHoiThongTinCaNhan daLuu = (await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA,
            HttpStatusCode.OK, luuChung))!;
        BaoDam(daLuu.HoTen == "Khách lưu chung"
            && daLuu.CacDiaChi.Single().DiaChiDayDu == "Địa chỉ lưu cùng liên hệ",
            "Một yêu cầu phải lưu được cả liên hệ và địa chỉ.");
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.OK,
            luuChung.DiaChi, DuongDan + "/dia-chi/" + maDiaChi);

        PhanHoiThongTinCaNhan hoSoB = (await GuiAsync(mayKhach, HttpMethod.Post, duLieu.MaTruyCapB,
            HttpStatusCode.Created, diaChiBanDau, DuongDan + "/dia-chi"))!;
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.NotFound, new
        {
            HoTen = "Không được lưu", SoDienThoai = duLieu.DienThoaiA,
            DiaChi = new
            {
                MaDiaChi = hoSoB.CacDiaChi.Single().MaDiaChi, NguoiNhan = "Sai chủ",
                SoDienThoaiNhan = duLieu.DienThoaiA, DiaChiDayDu = "Không được lưu"
            }
        });
        PhanHoiThongTinCaNhan sauSaiChu = (await GuiAsync(mayKhach, HttpMethod.Get, duLieu.MaTruyCapA,
            HttpStatusCode.OK))!;
        BaoDam(sauSaiChu.HoTen == daLuu.HoTen, "Sai chủ địa chỉ không được lưu riêng liên hệ.");

        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.BadRequest, new
        {
            HoTen = "Không được lưu", SoDienThoai = duLieu.DienThoaiA,
            DiaChi = new { MaDiaChi = maDiaChi, NguoiNhan = "Mới", SoDienThoaiNhan = "sai", DiaChiDayDu = "Mới" }
        });
        await GuiAsync(mayKhach, HttpMethod.Put, duLieu.MaTruyCapA, HttpStatusCode.Conflict, new
        {
            HoTen = "Không được lưu", SoDienThoai = duLieu.DienThoaiB, DiaChi = luuChung.DiaChi
        });

        KhoHoSoTheoDoi kho = new(ketNoi);
        kho.GiaLapLoiDiaChi = true;
        bool daLoi = false;
        try
        {
            kho.TaoDichVu().CapNhatHoSo(duLieu.MaTaiKhoanA, "Liên hệ phải rollback", duLieu.DienThoaiA,
                null, maDiaChi, "Địa chỉ lỗi", duLieu.DienThoaiA, "Không được lưu");
        }
        catch (InvalidOperationException)
        {
            daLoi = true;
        }

        BaoDam(daLoi && kho.CacLoiGoi.SequenceEqual(new[]
        {
            "TimTheoTaiKhoan", "LayTheoKhach", "BatDau", "CapNhatLienHe", "CapNhatDiaChi", "Rollback"
        }), "UC-03.2 phải gọi đúng thứ tự và rollback khi bước địa chỉ lỗi.");
        PhanHoiThongTinCaNhan sauRollback = (await GuiAsync(mayKhach, HttpMethod.Get, duLieu.MaTruyCapA,
            HttpStatusCode.OK))!;
        BaoDam(sauRollback.HoTen == daLuu.HoTen
            && sauRollback.CacDiaChi.Single().DiaChiDayDu == daLuu.CacDiaChi.Single().DiaChiDayDu,
            "SQL Server phải hoàn tác cả liên hệ khi lỗi ghi địa chỉ.");

        kho.GiaLapLoiDiaChi = false;
        kho.CacLoiGoi.Clear();
        kho.TaoDichVu().CapNhatHoSo(duLieu.MaTaiKhoanA, "Lưu chung thành công", duLieu.DienThoaiA,
            null, maDiaChi, "Người nhận thành công", duLieu.DienThoaiA, "Địa chỉ thành công");
        BaoDam(kho.CacLoiGoi.Take(6).SequenceEqual(new[]
        {
            "TimTheoTaiKhoan", "LayTheoKhach", "BatDau", "CapNhatLienHe", "CapNhatDiaChi", "Commit"
        }), "Luồng thành công phải ghi liên hệ trước địa chỉ rồi mới commit.");
        PhanHoiThongTinCaNhan thanhCong = (await GuiAsync(mayKhach, HttpMethod.Get, duLieu.MaTruyCapA,
            HttpStatusCode.OK))!;
        BaoDam(thanhCong.HoTen == "Lưu chung thành công"
            && thanhCong.CacDiaChi.Single().DiaChiDayDu == "Địa chỉ thành công",
            "Cả hai thay đổi phải được commit.");
        BaoDam(duLieu.SnapshotKhongDoi(), "Lưu chung không được sửa snapshot đơn cũ.");
    }

    /// <summary>Dừng đúng tình huống đang kiểm tra nếu kết quả không đạt.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
