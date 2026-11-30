using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.DungChung;

/// <summary>Mở API kiểm tra trên cổng riêng và tự dọn tiến trình do chính đối tượng tạo.</summary>
internal sealed class MayChuApiKiemThu : IDisposable
{
    private readonly Process tienTrinh;
    private bool daKhoiDong;

    public IConfigurationRoot CauHinh { get; }
    public Uri DiaChiApi { get; }
    public HttpClient KhachHttp { get; }

    /// <summary>Đọc cấu hình cục bộ và chọn cổng tạm, không in chuỗi kết nối hoặc bí mật.</summary>
    public MayChuApiKiemThu()
    {
        string thuMucApi = Path.GetFullPath("BackEnd/API");
        CauHinh = new ConfigurationBuilder()
            .SetBasePath(thuMucApi)
            .AddJsonFile("appsettings.json")
            .AddJsonFile("appsettings.Local.json")
            .AddEnvironmentVariables()
            .Build();
        using TcpListener congTam = new(IPAddress.Loopback, 0);
        congTam.Start();
        DiaChiApi = new Uri($"http://127.0.0.1:{((IPEndPoint)congTam.LocalEndpoint).Port}");
        KhachHttp = new HttpClient { BaseAddress = DiaChiApi, Timeout = TimeSpan.FromSeconds(10) };
        ProcessStartInfo thongTin = new("dotnet")
        {
            WorkingDirectory = thuMucApi,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add(typeof(LoViSong.API.Program).Assembly.Location);
        thongTin.Environment["ASPNETCORE_URLS"] = DiaChiApi.ToString();
        tienTrinh = new Process { StartInfo = thongTin };
    }

    /// <summary>Khởi động API và chỉ tiếp tục khi kết nối database sẵn sàng.</summary>
    public async Task KhoiDongAsync()
    {
        tienTrinh.Start();
        daKhoiDong = true;
        tienTrinh.BeginOutputReadLine();
        tienTrinh.BeginErrorReadLine();
        for (int lanCho = 0; lanCho < 40; lanCho++)
        {
            if (tienTrinh.HasExited)
            {
                throw new InvalidOperationException("API kiểm tra không khởi động được.");
            }

            try
            {
                using HttpResponseMessage phanHoi = await KhachHttp.GetAsync("/health/database");
                if (phanHoi.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Chờ cổng riêng của tiến trình mới, không thao tác API người dùng đang mở.
            }

            await Task.Delay(250);
        }

        throw new InvalidOperationException("API kiểm tra chưa sẵn sàng.");
    }

    /// <summary>Chỉ dừng API do bộ kiểm tra mở và giải phóng khách HTTP.</summary>
    public void Dispose()
    {
        if (daKhoiDong && !tienTrinh.HasExited)
        {
            tienTrinh.Kill(entireProcessTree: true);
            tienTrinh.WaitForExit(5000);
        }

        tienTrinh.Dispose();
        KhachHttp.Dispose();
        (CauHinh as IDisposable)?.Dispose();
    }
}
