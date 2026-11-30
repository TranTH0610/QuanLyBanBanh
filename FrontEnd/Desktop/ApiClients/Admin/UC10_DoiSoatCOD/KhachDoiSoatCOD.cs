using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Requests.Admin.UC10_DoiSoatCOD;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;

namespace LoViSong.Desktop.ApiClients.Admin.UC10_DoiSoatCOD;

/// <summary>Gọi API đối soát bằng phiên Admin trong bộ nhớ.</summary>
internal sealed class KhachDoiSoatCOD : IDisposable
{
    private readonly HttpClient mayKhach;
    private readonly PhanHoiDangNhap? phien;

    /// <summary>Nhận phiên đăng nhập và kết nối HTTP tùy chọn.</summary>
    public KhachDoiSoatCOD(PhanHoiDangNhap? phienDangNhap, HttpClient? ketNoi = null)
    {
        phien = phienDangNhap;
        mayKhach = ketNoi ?? new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL") ?? "http://127.0.0.1:5080"),
            Timeout = TimeSpan.FromSeconds(12)
        };
    }

    /// <summary>Tra cứu ngày địa phương, gửi khoảng thời gian UTC đến API.</summary>
    public async Task<List<PhanHoiKhoanCOD>> TraCuuAsync(DateTime tuNgay, DateTime denNgay, string tuKhoa, string trangThai, CancellationToken huy)
    {
        string batDau = Uri.EscapeDataString(tuNgay.Date.ToUniversalTime().ToString("O"));
        string ketThuc = Uri.EscapeDataString(denNgay.Date.AddDays(1).AddTicks(-1).ToUniversalTime().ToString("O"));
        string duongDan = $"/api/doi-soat-cod?TuNgay={batDau}&DenNgay={ketThuc}"
            + "&TuKhoa=" + Uri.EscapeDataString(tuKhoa) + "&TrangThai=" + Uri.EscapeDataString(trangThai);
        using var phanHoi = await GuiAsync(HttpMethod.Get, duongDan, null, huy);
        return await phanHoi.Content.ReadFromJsonAsync<List<PhanHoiKhoanCOD>>(huy) ?? new();
    }

    /// <summary>Đọc chi tiết mới nhất trước khi mở hộp kiểm tra.</summary>
    public async Task<PhanHoiKhoanCOD> XemChiTietAsync(int maPhieu, CancellationToken huy)
    {
        using var phanHoi = await GuiAsync(HttpMethod.Get, "/api/doi-soat-cod/" + maPhieu, null, huy);
        return await phanHoi.Content.ReadFromJsonAsync<PhanHoiKhoanCOD>(huy)
            ?? throw new InvalidOperationException("Không đọc được khoản COD.");
    }

    /// <summary>Lưu kết quả cùng phiên bản đã đọc để phát hiện cập nhật đồng thời.</summary>
    public async Task LuuAsync(int maPhieu, YeuCauKiemTraCOD yeuCau, CancellationToken huy)
    {
        using var phanHoi = await GuiAsync(HttpMethod.Put, "/api/admin/doi-soat-cod/" + maPhieu, yeuCau, huy);
    }

    /// <summary>Gắn token từng yêu cầu và chuyển lỗi API thành thông báo dễ đọc.</summary>
    private async Task<HttpResponseMessage> GuiAsync(HttpMethod phuongThuc, string duongDan, object? duLieu, CancellationToken huy)
    {
        if (phien?.VaiTro != "ADMIN" || phien.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new UnauthorizedAccessException("Vui lòng đăng nhập lại bằng tài khoản Admin.");
        }

        using HttpRequestMessage yeuCau = new(phuongThuc, duongDan);
        yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null) yeuCau.Content = JsonContent.Create(duLieu);
        HttpResponseMessage phanHoi = await mayKhach.SendAsync(yeuCau, huy);
        if (phanHoi.IsSuccessStatusCode) return phanHoi;

        string thongBao = "Không thể xử lý đối soát. Vui lòng tải lại trước khi thử tiếp.";
        try
        {
            using JsonDocument noiDung = JsonDocument.Parse(await phanHoi.Content.ReadAsStringAsync(huy));
            if (noiDung.RootElement.TryGetProperty("title", out var tieuDe)) thongBao = tieuDe.GetString() ?? thongBao;
        }
        catch (JsonException)
        {
            // Lỗi ngoài JSON vẫn dùng thông báo chung, không hiển thị nội dung máy chủ.
        }

        var trangThai = phanHoi.StatusCode;
        phanHoi.Dispose();
        throw new HttpRequestException(thongBao, null, trangThai);
    }

    /// <summary>Giải phóng kết nối khi rời màn hình.</summary>
    public void Dispose()
    {
        mayKhach.Dispose();
    }
}
