using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;

namespace LoViSong.Desktop.ApiClients.Admin.UC12_BaoCaoThongKe;

/// <summary>Đọc báo cáo từ API bằng phiên Admin hiện tại.</summary>
internal sealed class KhachBaoCao : IDisposable
{
    private readonly PhanHoiDangNhap? phien;
    private readonly HttpClient mayKhach;

    /// <summary>Nhận phiên từ đăng nhập, dùng địa chỉ API đã cấu hình trên máy.</summary>
    public KhachBaoCao(PhanHoiDangNhap? phienDangNhap)
    {
        phien = phienDangNhap;
        mayKhach = new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL") ?? "http://127.0.0.1:5080"),
            Timeout = TimeSpan.FromSeconds(15)
        };
    }

    /// <summary>Chuyển trọn ngày địa phương thành khoảng UTC, giữ độ chính xác DATETIME2(7).</summary>
    public async Task<PhanHoiBaoCao> XemAsync(DateTime tuNgay, DateTime denNgay, CancellationToken huy)
    {
        if (phien?.VaiTro != "ADMIN" || phien.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new UnauthorizedAccessException("Vui lòng đăng nhập lại bằng tài khoản Admin.");
        }

        string batDau = Uri.EscapeDataString(tuNgay.Date.ToUniversalTime().ToString("O"));
        string ketThuc = Uri.EscapeDataString(denNgay.Date.AddDays(1).AddTicks(-1).ToUniversalTime().ToString("O"));
        using HttpRequestMessage yeuCau = new(HttpMethod.Get, $"/api/admin/bao-cao?TuNgay={batDau}&DenNgay={ketThuc}");
        yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        using var phanHoi = await mayKhach.SendAsync(yeuCau, huy);
        if (!phanHoi.IsSuccessStatusCode)
        {
            string thongBao = "Không đọc được báo cáo. Vui lòng thử lại.";
            try
            {
                using var noiDung = JsonDocument.Parse(await phanHoi.Content.ReadAsStringAsync(huy));
                if (noiDung.RootElement.TryGetProperty("title", out var tieuDe))
                {
                    thongBao = tieuDe.GetString() ?? thongBao;
                }
            }
            catch (JsonException)
            {
                // Phản hồi ngoài JSON vẫn dùng thông báo chung.
            }

            throw new HttpRequestException(thongBao, null, phanHoi.StatusCode);
        }

        return await phanHoi.Content.ReadFromJsonAsync<PhanHoiBaoCao>(huy)
            ?? throw new InvalidOperationException("Kết quả báo cáo không hợp lệ.");
    }

    /// <summary>Giải phóng kết nối khi rời trang.</summary>
    public void Dispose()
    {
        mayKhach.Dispose();
    }
}
