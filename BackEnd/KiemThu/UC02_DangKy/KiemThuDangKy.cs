using System.Data;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using LoViSong.API.Authorization;
using LoViSong.Contracts.Responses.KhachHang.UC02_DangKy;
using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.UC02_DangKy;

/// <summary>Kiểm tra riêng đăng ký UC-02 với SQL Server thật và dọn đúng dữ liệu do lần chạy tạo.</summary>
public static class KiemThuDangKy
{
    private static readonly string TienTo = "dk_" + Guid.NewGuid().ToString("N")[..20];
    private static readonly string MatKhauThu = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)) + " ";
    private static readonly int DauDienThoai = RandomNumberGenerator.GetInt32(10000000, 90000000);
    private static int _soTaiKhoan;
    private static int _soTruongHopDat;

    /// <summary>Khởi động API trên cổng riêng; chọn kiểm tra API hoặc Web bằng tham số --web.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        string thuMucApi = Path.GetFullPath("BackEnd/API");
        IConfigurationRoot cauHinh = new ConfigurationBuilder()
            .SetBasePath(thuMucApi)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Local.json")
            .AddEnvironmentVariables()
            .Build();
        string chuoiKetNoi = cauHinh.GetConnectionString("QuanLyBanBanh")!;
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

            if (thamSo.Contains("--web"))
            {
                await KiemTraWebAsync(diaChiApi);
            }
            else
            {
                await KiemTraApiAsync(mayKhach, chuoiKetNoi);
                Console.WriteLine($"ĐẠT: {_soTruongHopDat} trường hợp API UC-02.");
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

            await DonDuLieuAsync(chuoiKetNoi);
        }
    }

    /// <summary>Tạo tiến trình API riêng, không đưa chuỗi kết nối hoặc mật khẩu vào tham số.</summary>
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
        thongTin.ArgumentList.Add(Path.Combine(thuMucApi, "bin/Debug/net8.0/LoViSong.API.dll"));
        thongTin.Environment["ASPNETCORE_URLS"] = diaChiApi.ToString();
        return new Process { StartInfo = thongTin };
    }

    /// <summary>Chờ API mở được SQL Server trước khi kiểm tra đăng ký.</summary>
    private static async Task ChoApiAsync(HttpClient mayKhach, Process api)
    {
        for (int lanCho = 0; lanCho < 40; lanCho++)
        {
            if (api.HasExited)
            {
                throw new InvalidOperationException("API không khởi động được.");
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
                // Chờ ngắn trong giới hạn khởi động của tiến trình kiểm tra.
            }

            await Task.Delay(250);
        }

        throw new InvalidOperationException("API chưa sẵn sàng sau mười giây.");
    }

    /// <summary>Tạo yêu cầu riêng biệt cho từng trường hợp, không dùng thông tin người thật.</summary>
    private static Dictionary<string, object?> TaoYeuCau()
    {
        int soThuTu = ++_soTaiKhoan;
        return new Dictionary<string, object?>
        {
            ["tenDangNhap"] = TienTo + soThuTu,
            ["matKhau"] = MatKhauThu,
            ["xacNhanMatKhau"] = MatKhauThu,
            ["hoTen"] = "Khách kiểm tra UC-02",
            ["soDienThoai"] = "09" + (DauDienThoai + soThuTu),
            ["email"] = null
        };
    }

    /// <summary>Gửi một yêu cầu và đối chiếu HTTP, không in dữ liệu hoặc bí mật ra log.</summary>
    private static async Task<PhanHoiDangKy?> GuiAsync(
        HttpClient mayKhach,
        Dictionary<string, object?> yeuCau,
        HttpStatusCode maMongDoi)
    {
        using HttpResponseMessage phanHoi = await mayKhach.PostAsJsonAsync("/api/dang-ky", yeuCau);
        BaoDam(phanHoi.StatusCode == maMongDoi,
            $"Đăng ký mong đợi HTTP {(int)maMongDoi}, nhận {(int)phanHoi.StatusCode}.");
        _soTruongHopDat++;

        if (maMongDoi != HttpStatusCode.Created)
        {
            return null;
        }

        string noiDung = await phanHoi.Content.ReadAsStringAsync();
        BaoDam(!noiDung.Contains("matKhau", StringComparison.OrdinalIgnoreCase)
            && !noiDung.Contains("maTruyCap", StringComparison.OrdinalIgnoreCase),
            "Đăng ký không được trả mật khẩu, giá trị băm hoặc phiên đăng nhập.");
        return await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangKy>();
    }

    /// <summary>Kiểm tra đăng ký, dữ liệu trùng, đầu vào, cạnh tranh và hoàn tác giao dịch.</summary>
    private static async Task KiemTraApiAsync(HttpClient mayKhach, string chuoiKetNoi)
    {
        Dictionary<string, object?> dauTien = TaoYeuCau();
        dauTien["vaiTro"] = "ADMIN";
        dauTien["trangThai"] = "LOCKED";
        PhanHoiDangKy moi = (await GuiAsync(mayKhach, dauTien, HttpStatusCode.Created))!;

        Dictionary<string, object?> coEmail = TaoYeuCau();
        coEmail["email"] = "  " + TienTo.ToUpperInvariant() + "@EXAMPLE.TEST  ";
        await GuiAsync(mayKhach, coEmail, HttpStatusCode.Created);
        Dictionary<string, object?> emailRong = TaoYeuCau();
        emailRong["email"] = "  ";
        await GuiAsync(mayKhach, emailRong, HttpStatusCode.Created);

        Dictionary<string, object?> trungTen = TaoYeuCau();
        trungTen["tenDangNhap"] = dauTien["tenDangNhap"];
        await GuiAsync(mayKhach, trungTen, HttpStatusCode.Conflict);
        Dictionary<string, object?> trungDienThoai = TaoYeuCau();
        trungDienThoai["soDienThoai"] = dauTien["soDienThoai"];
        await GuiAsync(mayKhach, trungDienThoai, HttpStatusCode.Conflict);
        Dictionary<string, object?> trungEmail = TaoYeuCau();
        trungEmail["email"] = TienTo.ToLowerInvariant() + "@example.test";
        await GuiAsync(mayKhach, trungEmail, HttpStatusCode.Conflict);

        (string Truong, object? GiaTri)[] duLieuSai =
        [
            ("hoTen", " "),
            ("tenDangNhap", new string('x', 51)),
            ("soDienThoai", "abc"),
            ("email", "email_sai"),
            ("matKhau", "123"),
            ("xacNhanMatKhau", "khong_khop"),
            ("matKhau", null)
        ];
        foreach (var truongHop in duLieuSai)
        {
            Dictionary<string, object?> yeuCau = TaoYeuCau();
            yeuCau[truongHop.Truong] = truongHop.GiaTri;
            await GuiAsync(mayKhach, yeuCau, HttpStatusCode.BadRequest);
        }

        using HttpResponseMessage dangNhap = await mayKhach.PostAsJsonAsync("/api/dang-nhap", new
        {
            TenDangNhap = dauTien["tenDangNhap"],
            MatKhau = MatKhauThu
        });
        BaoDam(dangNhap.StatusCode == HttpStatusCode.OK, "Tài khoản vừa tạo phải đăng nhập được.");
        _soTruongHopDat++;

        await KiemTraDuLieuAsync(chuoiKetNoi, moi, TienTo.ToLowerInvariant() + "@example.test");
        await KiemTraCanhTranhAsync(mayKhach, chuoiKetNoi);
        KiemTraRollback(chuoiKetNoi, dauTien["soDienThoai"]!.ToString()!);
    }

    /// <summary>Đối chiếu quyền, trạng thái, giá trị băm và email NULL tại database thật.</summary>
    private static async Task KiemTraDuLieuAsync(string chuoiKetNoi, PhanHoiDangKy moi, string email)
    {
        await using SqlConnection ketNoi = new(chuoiKetNoi);
        await ketNoi.OpenAsync();
        const string cauLenh = """
            SELECT t.vai_tro, t.trang_thai, t.mat_khau_bam, k.trang_thai, k.email, k.khach_hang_id
            FROM dbo.TAI_KHOAN t JOIN dbo.KHACH_HANG k ON k.tai_khoan_id = t.tai_khoan_id
            WHERE t.tai_khoan_id = @ma;
            """;
        await using (SqlCommand lenh = new(cauLenh, ketNoi))
        {
            lenh.Parameters.Add("@ma", SqlDbType.Int).Value = moi.MaTaiKhoan;
            await using SqlDataReader dong = await lenh.ExecuteReaderAsync();
            BaoDam(await dong.ReadAsync(), "Phải có hồ sơ gắn với tài khoản mới.");
            BaoDam(dong.GetString(0) == "KHACH_HANG" && dong.GetString(1) == "ACTIVE"
                && dong.GetString(3) == "NORMAL" && dong.IsDBNull(4)
                && dong.GetInt32(5) == moi.MaKhachHang, "Quyền hoặc hồ sơ mới không đúng.");
            BaoDam(dong.GetString(2) != MatKhauThu
                && new BoKiemTraMatKhau().KiemTra(dong.GetString(2), MatKhauThu),
                "Database chỉ được lưu giá trị băm khớp mật khẩu đăng ký.");
        }

        await using SqlCommand lenhEmail = new(
            "SELECT COUNT(*) FROM dbo.KHACH_HANG WHERE email = @email;", ketNoi);
        lenhEmail.Parameters.Add("@email", SqlDbType.NVarChar, 254).Value = email;
        BaoDam((int)(await lenhEmail.ExecuteScalarAsync())! == 1, "Email phải được chuẩn hóa và duy nhất.");
        _soTruongHopDat++;
    }

    /// <summary>Hai đăng ký cùng điện thoại chỉ được tạo một cặp tài khoản và hồ sơ.</summary>
    private static async Task KiemTraCanhTranhAsync(HttpClient mayKhach, string chuoiKetNoi)
    {
        Dictionary<string, object?> thuNhat = TaoYeuCau();
        Dictionary<string, object?> thuHai = TaoYeuCau();
        thuHai["soDienThoai"] = thuNhat["soDienThoai"];
        HttpResponseMessage[] phanHoi = await Task.WhenAll(
            mayKhach.PostAsJsonAsync("/api/dang-ky", thuNhat),
            mayKhach.PostAsJsonAsync("/api/dang-ky", thuHai));
        try
        {
            BaoDam(phanHoi.Count(x => x.StatusCode == HttpStatusCode.Created) == 1
                && phanHoi.Count(x => x.StatusCode == HttpStatusCode.Conflict) == 1,
                "Đăng ký cạnh tranh phải có đúng một thành công và một báo trùng.");
        }
        finally
        {
            foreach (HttpResponseMessage ketQua in phanHoi)
            {
                ketQua.Dispose();
            }
        }

        await using SqlConnection ketNoi = new(chuoiKetNoi);
        await ketNoi.OpenAsync();
        await using SqlCommand lenh = new(
            "SELECT COUNT(*) FROM dbo.TAI_KHOAN WHERE ten_dang_nhap IN (@mot, @hai);", ketNoi);
        lenh.Parameters.Add("@mot", SqlDbType.NVarChar, 50).Value = thuNhat["tenDangNhap"];
        lenh.Parameters.Add("@hai", SqlDbType.NVarChar, 50).Value = thuHai["tenDangNhap"];
        BaoDam((int)(await lenh.ExecuteScalarAsync())! == 1, "Không được để lại tài khoản dở dang khi trùng liên hệ.");
        _soTruongHopDat++;
    }

    /// <summary>Cố tình gây lỗi hồ sơ sau INSERT tài khoản để xác minh rollback thực sự.</summary>
    private static void KiemTraRollback(string chuoiKetNoi, string dienThoaiDaCo)
    {
        SqlConnectionFactory boKetNoi = new(chuoiKetNoi);
        GiaoDichDuLieu giaoDich = new(boKetNoi);
        BoKiemTraMatKhau boBam = new();
        KhoTaiKhoan khoTaiKhoan = new(boKetNoi, boBam, giaoDich);
        KhoKhachHang khoKhachHang = new(boKetNoi, giaoDich);
        string tenCanRollback = TienTo + "rollback";
        bool daGapLoi = false;
        try
        {
            giaoDich.ThucHien(() =>
            {
                var taiKhoan = khoTaiKhoan.TaoTaiKhoan(tenCanRollback, boBam.Bam(MatKhauThu), "KHACH_HANG");
                return khoKhachHang.TaoHoSo(taiKhoan.MaTaiKhoan, "Thử rollback", dienThoaiDaCo, null);
            });
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            daGapLoi = true;
        }

        BaoDam(daGapLoi && !khoTaiKhoan.KiemTraTrungTen(tenCanRollback),
            "Lỗi tạo hồ sơ phải hoàn tác tài khoản trong cùng giao dịch.");
        _soTruongHopDat++;
    }

    /// <summary>Chạy riêng Web UC-02; tài khoản tạo qua UI dùng tiền tố riêng của lần kiểm tra.</summary>
    private static async Task KiemTraWebAsync(Uri diaChiApi)
    {
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC02_DangKy/KiemTraDangKy.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = diaChiApi.ToString();
        thongTin.Environment["LOVISONG_KIEM_THU_TIEN_TO"] = TienTo;
        thongTin.Environment["LOVISONG_KIEM_THU_MAT_KHAU"] = MatKhauThu;
        thongTin.Environment["LOVISONG_KIEM_THU_DIEN_THOAI"] = "09" + DauDienThoai;
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web UC-02 không đạt.");
    }

    /// <summary>Xóa hồ sơ trước rồi tài khoản có đúng tiền tố ngẫu nhiên của lần chạy này.</summary>
    private static async Task DonDuLieuAsync(string chuoiKetNoi)
    {
        const string cauLenh = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DELETE k FROM dbo.KHACH_HANG k JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
            WHERE LEFT(t.ten_dang_nhap, LEN(@tien_to)) = @tien_to;
            DELETE FROM dbo.TAI_KHOAN WHERE LEFT(ten_dang_nhap, LEN(@tien_to)) = @tien_to;
            COMMIT;
            """;
        await using SqlConnection ketNoi = new(chuoiKetNoi);
        await ketNoi.OpenAsync();
        await using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@tien_to", SqlDbType.NVarChar, 50).Value = TienTo;
        await lenh.ExecuteNonQueryAsync();
        Console.WriteLine("Đã dọn dữ liệu kiểm tra UC-02.");
    }

    /// <summary>Dừng đúng trường hợp đang kiểm tra khi điều kiện không đạt.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
