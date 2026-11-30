using System.Data;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using LoViSong.API.Configuration;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC01_DangNhap;

/// <summary>Kiểm tra riêng API UC-01 với tài khoản tạm; luôn dọn dữ liệu đã tạo.</summary>
public static class KiemThuDangNhap
{
    private static readonly string TienToTaiKhoan = "kt_" + Guid.NewGuid().ToString("N");
    private static readonly string MatKhauThu = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) + " ";
    private static readonly List<string> TenTaiKhoanTam = [];
    private static int _soTruongHopDat;

    /// <summary>Chạy API trên cổng riêng và chỉ kiểm tra các tình huống của đăng nhập.</summary>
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
        CauHinhDangNhap cauHinhPhien = CauHinhDangNhap.DocTu(cauHinh);
        using Process tienTrinhApi = TaoTienTrinhApi(thuMucApi, out Uri diaChiApi);
        bool daKhoiDongApi = false;

        try
        {
            await TaoTaiKhoanTamAsync(chuoiKetNoi);
            tienTrinhApi.Start();
            daKhoiDongApi = true;
            tienTrinhApi.BeginOutputReadLine();
            tienTrinhApi.BeginErrorReadLine();

            using HttpClient mayKhach = new() { BaseAddress = diaChiApi };
            await ChoApiSanSangAsync(mayKhach, tienTrinhApi);
            if (thamSo.Contains("--giao-dien"))
            {
                await KiemTraGiaoDienAsync(diaChiApi, thamSo);
            }
            else
            {
                await KiemTraDangNhapAsync(mayKhach, cauHinhPhien);
                Console.WriteLine($"ĐẠT: {_soTruongHopDat} trường hợp UC-01.");
            }
            return 0;
        }
        catch (Exception loi)
        {
            string thongBao = loi is InvalidOperationException ? loi.Message : loi.GetType().Name;
            Console.Error.WriteLine("KHÔNG ĐẠT: " + thongBao);
            return 1;
        }
        finally
        {
            // Chỉ dừng tiến trình API do lần kiểm tra này tạo ra.
            if (daKhoiDongApi && !tienTrinhApi.HasExited)
            {
                tienTrinhApi.Kill(entireProcessTree: true);
                await tienTrinhApi.WaitForExitAsync();
            }

            await XoaTaiKhoanTamAsync(chuoiKetNoi);
        }
    }

    /// <summary>Chạy riêng kiểm tra kết nối giao diện bằng tài khoản tạm, không chạy lại bộ API.</summary>
    private static async Task KiemTraGiaoDienAsync(Uri diaChiApi, string[] thamSo)
    {
        string[] lenhKiemTra =
        [
            "FrontEnd/Web/KiemThu/UC01_DangNhap/KiemTraDangNhap.cjs",
            "FrontEnd/Desktop/bin/Debug/net8.0-windows/LoViSong.Desktop.dll"
        ];

        foreach (string duongDan in lenhKiemTra)
        {
            bool laWeb = duongDan.EndsWith(".cjs", StringComparison.Ordinal);
            if ((laWeb && thamSo.Contains("--desktop")) || (!laWeb && thamSo.Contains("--web")))
            {
                continue;
            }

            ProcessStartInfo thongTin = new(laWeb ? "node" : "dotnet")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            thongTin.ArgumentList.Add(Path.GetFullPath(duongDan));
            if (!laWeb)
            {
                thongTin.ArgumentList.Add("--kiem-tra-dang-nhap");
            }

            // Chỉ truyền bí mật qua môi trường của tiến trình con, không đưa vào tham số/log.
            thongTin.Environment["LOVISONG_API_URL"] = diaChiApi.ToString();
            thongTin.Environment["LOVISONG_KIEM_THU_TIEN_TO"] = TienToTaiKhoan;
            thongTin.Environment["LOVISONG_KIEM_THU_MAT_KHAU"] = MatKhauThu;
            using Process tienTrinh = Process.Start(thongTin)!;
            Task<string> ketQua = tienTrinh.StandardOutput.ReadToEndAsync();
            Task<string> loi = tienTrinh.StandardError.ReadToEndAsync();
            await tienTrinh.WaitForExitAsync();
            Console.Write(await ketQua);
            Console.Error.Write(await loi);
            BaoDam(tienTrinh.ExitCode == 0, "Kiểm tra đăng nhập giao diện không đạt.");
        }
    }

    /// <summary>Chuẩn bị tiến trình riêng; không ghi đầu ra chứa dữ liệu xác thực.</summary>
    private static Process TaoTienTrinhApi(string thuMucApi, out Uri diaChiApi)
    {
        using TcpListener congTam = new(IPAddress.Loopback, 0);
        congTam.Start();
        int cong = ((IPEndPoint)congTam.LocalEndpoint).Port;
        diaChiApi = new Uri($"http://127.0.0.1:{cong}");

        ProcessStartInfo thongTin = new("dotnet")
        {
            WorkingDirectory = thuMucApi,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(Path.Combine(thuMucApi, "bin/Debug/net8.0/LoViSong.API.dll"));
        thongTin.ArgumentList.Add("--urls");
        thongTin.ArgumentList.Add(diaChiApi.ToString());
        thongTin.Environment["ASPNETCORE_URLS"] = diaChiApi.ToString();
        return new Process { StartInfo = thongTin };
    }

    /// <summary>Chờ tối đa mười giây cho API kết nối được database thật.</summary>
    private static async Task ChoApiSanSangAsync(HttpClient mayKhach, Process tienTrinhApi)
    {
        for (int lanThu = 0; lanThu < 40; lanThu++)
        {
            if (tienTrinhApi.HasExited)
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
                // API chưa mở cổng; chờ ngắn rồi thử lại trong giới hạn khởi động.
            }

            await Task.Delay(250);
        }

        throw new InvalidOperationException("API chưa sẵn sàng sau mười giây.");
    }

    /// <summary>Tạo bốn vai trò cùng các trạng thái cần kiểm tra bằng tham số SQL.</summary>
    private static async Task TaoTaiKhoanTamAsync(string chuoiKetNoi)
    {
        string[] vaiTroCanThu = ["KHACH_HANG", "NHAN_VIEN", "GIAO_HANG", "ADMIN", "LOCKED", "INACTIVE", "HASH_HONG"];
        string matKhauBam = new PasswordHasher<object>().HashPassword(new object(), MatKhauThu);
        await using SqlConnection ketNoi = new(chuoiKetNoi);
        await ketNoi.OpenAsync();

        foreach (string truongHop in vaiTroCanThu)
        {
            string tenDangNhap = TienToTaiKhoan + truongHop;
            TenTaiKhoanTam.Add(tenDangNhap);
            const string cauLenh = """
                INSERT INTO dbo.TAI_KHOAN (ten_dang_nhap, mat_khau_bam, vai_tro, trang_thai, created_at)
                VALUES (@ten, @bam, @vai_tro, @trang_thai, SYSUTCDATETIME());
                """;

            await using SqlCommand lenh = new(cauLenh, ketNoi);
            lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 50).Value = tenDangNhap;
            lenh.Parameters.Add("@bam", SqlDbType.NVarChar, 255).Value = truongHop == "HASH_HONG" ? "hash_khong_hop_le" : matKhauBam;
            lenh.Parameters.Add("@vai_tro", SqlDbType.NVarChar, 20).Value =
                truongHop is "LOCKED" or "INACTIVE" or "HASH_HONG" ? "KHACH_HANG" : truongHop;
            lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value =
                truongHop is "LOCKED" or "INACTIVE" ? truongHop : "ACTIVE";
            await lenh.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Kiểm tra quyền từ database, phản hồi lỗi và chữ ký/thời hạn của phiên.</summary>
    private static async Task KiemTraDangNhapAsync(HttpClient mayKhach, CauHinhDangNhap cauHinhPhien)
    {
        foreach (string vaiTro in new[] { "KHACH_HANG", "NHAN_VIEN", "GIAO_HANG", "ADMIN" })
        {
            using HttpResponseMessage phanHoi = await mayKhach.PostAsJsonAsync("/api/dang-nhap", new
            {
                TenDangNhap = " " + TienToTaiKhoan + vaiTro + " ",
                MatKhau = MatKhauThu,
                VaiTro = "ADMIN" // Người gọi không được tự nâng quyền bằng dữ liệu gửi lên.
            });
            BaoDam(phanHoi.StatusCode == HttpStatusCode.OK, "Đăng nhập đúng vai trò " + vaiTro);
            string noiDung = await phanHoi.Content.ReadAsStringAsync();
            BaoDam(!noiDung.Contains("matKhau", StringComparison.OrdinalIgnoreCase), "Phản hồi không lộ mật khẩu/băm");

            PhanHoiDangNhap phien = (await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!;
            JwtSecurityTokenHandler boDocPhien = new() { MapInboundClaims = false };
            ClaimsPrincipal danhTinh = boDocPhien.ValidateToken(
                phien.MaTruyCap, cauHinhPhien.TaoThamSoXacThuc(), out _);
            BaoDam(phien.VaiTro == vaiTro && danhTinh.IsInRole(vaiTro), "Vai trò lấy đúng từ database");
            BaoDam(danhTinh.FindFirst("sub")?.Value == phien.MaTaiKhoan.ToString(), "Phiên đúng mã tài khoản");
            BaoDam(phien.HetHanLuc > DateTimeOffset.UtcNow
                && phien.HetHanLuc <= DateTimeOffset.UtcNow.AddMinutes(cauHinhPhien.SoPhutHieuLuc), "Thời hạn phiên hợp lệ");
            BaoDam(phanHoi.Headers.CacheControl?.NoStore == true, "Không lưu cache phản hồi đăng nhập");
            _soTruongHopDat++;

            if (vaiTro == "KHACH_HANG")
            {
                KiemTraTuChoiPhienSai(phien.MaTruyCap, cauHinhPhien);
            }
        }

        await KiemTraMaPhanHoiAsync(mayKhach, "KHACH_HANG", "sai_mat_khau", HttpStatusCode.Unauthorized);
        await KiemTraMaPhanHoiAsync(mayKhach, "KHONG_TON_TAI", MatKhauThu, HttpStatusCode.Unauthorized);
        await KiemTraMaPhanHoiAsync(mayKhach, "LOCKED", MatKhauThu, HttpStatusCode.Forbidden);
        await KiemTraMaPhanHoiAsync(mayKhach, "INACTIVE", MatKhauThu, HttpStatusCode.Forbidden);
        await KiemTraMaPhanHoiAsync(mayKhach, "LOCKED", "sai_mat_khau", HttpStatusCode.Unauthorized);
        await KiemTraMaPhanHoiAsync(mayKhach, "HASH_HONG", MatKhauThu, HttpStatusCode.Unauthorized);
        await KiemTraMaPhanHoiAsync(mayKhach, "KHACH_HANG", MatKhauThu.TrimEnd(), HttpStatusCode.Unauthorized);

        await KiemTraYeuCauAsync(mayKhach, new { TenDangNhap = " ", MatKhau = MatKhauThu }, HttpStatusCode.BadRequest);
        await KiemTraYeuCauAsync(mayKhach, new { TenDangNhap = TienToTaiKhoan + "ADMIN" }, HttpStatusCode.BadRequest);
        await KiemTraYeuCauAsync(mayKhach, new { TenDangNhap = new string('a', 51), MatKhau = MatKhauThu }, HttpStatusCode.BadRequest);
        await KiemTraYeuCauAsync(mayKhach, new { TenDangNhap = "' OR 1=1 --", MatKhau = MatKhauThu }, HttpStatusCode.Unauthorized);
    }

    /// <summary>Kiểm tra chữ ký sai và thời hạn hết hiệu lực đều bị bộ xác thực từ chối.</summary>
    private static void KiemTraTuChoiPhienSai(string maTruyCap, CauHinhDangNhap cauHinhPhien)
    {
        TokenValidationParameters saiKhoa = cauHinhPhien.TaoThamSoXacThuc();
        saiKhoa.IssuerSigningKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(48));
        JwtSecurityToken phienHetHan = new(
            issuer: cauHinhPhien.NoiPhatHanh,
            audience: cauHinhPhien.NoiSuDung,
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: new SigningCredentials(
                cauHinhPhien.TaoKhoaBaoMat(), SecurityAlgorithms.HmacSha256));
        string maHetHan = new JwtSecurityTokenHandler().WriteToken(phienHetHan);

        (string MaTruyCap, TokenValidationParameters ThamSo)[] cacTruongHop =
        [
            (maTruyCap, saiKhoa),
            (maHetHan, cauHinhPhien.TaoThamSoXacThuc())
        ];

        foreach (var truongHop in cacTruongHop)
        {
            bool daTuChoi = false;
            try
            {
                new JwtSecurityTokenHandler().ValidateToken(
                    truongHop.MaTruyCap, truongHop.ThamSo, out _);
            }
            catch (SecurityTokenException)
            {
                daTuChoi = true;
            }

            BaoDam(daTuChoi, "Từ chối phiên sai chữ ký hoặc hết hạn");
            _soTruongHopDat++;
        }
    }

    /// <summary>Gửi tài khoản thử theo hậu tố và đối chiếu mã HTTP mong đợi.</summary>
    private static Task KiemTraMaPhanHoiAsync(HttpClient mayKhach, string hauTo, string matKhau, HttpStatusCode maMongDoi)
    {
        return KiemTraYeuCauAsync(mayKhach, new { TenDangNhap = TienToTaiKhoan + hauTo, MatKhau = matKhau }, maMongDoi);
    }

    /// <summary>Gửi một trường hợp lỗi mà không in tên tài khoản, mật khẩu hoặc mã truy cập.</summary>
    private static async Task KiemTraYeuCauAsync(HttpClient mayKhach, object yeuCau, HttpStatusCode maMongDoi)
    {
        using HttpResponseMessage phanHoi = await mayKhach.PostAsJsonAsync("/api/dang-nhap", yeuCau);
        BaoDam(phanHoi.StatusCode == maMongDoi, $"Mong đợi HTTP {(int)maMongDoi}, nhận {(int)phanHoi.StatusCode}");
        _soTruongHopDat++;
    }

    /// <summary>Chỉ xóa đúng các tên tài khoản duy nhất do lần kiểm tra này tạo.</summary>
    private static async Task XoaTaiKhoanTamAsync(string chuoiKetNoi)
    {
        await using SqlConnection ketNoi = new(chuoiKetNoi);
        await ketNoi.OpenAsync();
        foreach (string tenDangNhap in TenTaiKhoanTam)
        {
            await using SqlCommand lenh = new("DELETE FROM dbo.TAI_KHOAN WHERE ten_dang_nhap = @ten;", ketNoi);
            lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 50).Value = tenDangNhap;
            await lenh.ExecuteNonQueryAsync();
        }

        Console.WriteLine("Đã dọn tài khoản kiểm tra tạm.");
    }

    /// <summary>Dừng trường hợp hiện tại khi điều kiện kiểm tra không đạt.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
