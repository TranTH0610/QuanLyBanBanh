using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Requests.Admin.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;

namespace LoViSong.Desktop.ApiClients.Admin.UC14_QuanLyKhachHang;

/// <summary>Gửi yêu cầu UC-14 bằng phiên Admin trong bộ nhớ.</summary>
internal sealed class KhachQuanLyKhachHang : IDisposable
{
    private readonly PhanHoiDangNhap? phien;
    private readonly HttpClient mayKhach;

    /// <summary>Nhận phiên Admin; Desktop chỉ truy cập API.</summary>
    public KhachQuanLyKhachHang(PhanHoiDangNhap? phienDangNhap)
    {
        phien = phienDangNhap;
        mayKhach = new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL") ?? "http://127.0.0.1:5080"),
            Timeout = TimeSpan.FromSeconds(12)
        };
    }

    /// <summary>Tìm khách theo tên, điện thoại hoặc mã.</summary>
    public async Task<List<PhanHoiKhachHang>> TimKiemAsync(string tuKhoa, CancellationToken huy)
    {
        return await GuiAsync<List<PhanHoiKhachHang>>(HttpMethod.Get,
            "?tuKhoa=" + Uri.EscapeDataString(tuKhoa), null, huy) ?? new();
    }

    /// <summary>Đọc hồ sơ và lịch sử đơn mới nhất.</summary>
    public async Task<PhanHoiHoSoKhachHang> XemHoSoAsync(int maKhachHang, CancellationToken huy)
    {
        return await GuiAsync<PhanHoiHoSoKhachHang>(HttpMethod.Get, "/" + maKhachHang, null, huy)
            ?? throw new InvalidOperationException("Không đọc được hồ sơ khách hàng.");
    }

    /// <summary>Gửi trạng thái đã đọc để BackEnd phát hiện thay đổi trước khi lưu.</summary>
    public async Task DoiTrangThaiAsync(int maKhachHang, YeuCauKhoaMoKhachHang yeuCau, CancellationToken huy)
    {
        await GuiAsync<object>(HttpMethod.Put, "/" + maKhachHang + "/trang-thai", yeuCau, huy);
    }

    /// <summary>Gắn token, đọc lỗi an toàn và giữ nguyên mã HTTP cho xử lý xung đột.</summary>
    private async Task<T?> GuiAsync<T>(HttpMethod phuongThuc, string duongDan, object? duLieu, CancellationToken huy)
    {
        if (phien?.VaiTro != "ADMIN" || phien.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new UnauthorizedAccessException("Vui lòng đăng nhập lại bằng tài khoản Admin.");
        }

        using HttpRequestMessage yeuCau = new(phuongThuc, "/api/quan-ly-khach-hang" + duongDan);
        yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }

        using var phanHoi = await mayKhach.SendAsync(yeuCau, huy);
        if (!phanHoi.IsSuccessStatusCode)
        {
            string thongBao = "Chưa xử lý được dữ liệu khách hàng. Vui lòng tải lại.";
            try
            {
                using var noiDung = JsonDocument.Parse(await phanHoi.Content.ReadAsStringAsync(huy));
                if (noiDung.RootElement.TryGetProperty("errors", out var cacLoi))
                {
                    thongBao = string.Join(" ", cacLoi.EnumerateObject().SelectMany(loi => loi.Value.EnumerateArray())
                        .Select(loi => loi.GetString()));
                }
                else if (noiDung.RootElement.TryGetProperty("title", out var tieuDe))
                {
                    thongBao = tieuDe.GetString() ?? thongBao;
                }
            }
            catch (JsonException)
            {
                // Phản hồi ngoài JSON không được đưa thẳng lên giao diện.
            }

            throw new HttpRequestException(thongBao, null, phanHoi.StatusCode);
        }

        if (phanHoi.StatusCode == System.Net.HttpStatusCode.NoContent)
        {
            return default;
        }

        return await phanHoi.Content.ReadFromJsonAsync<T>(huy);
    }

    /// <summary>Giải phóng kết nối khi rời màn hình.</summary>
    public void Dispose()
    {
        mayKhach.Dispose();
    }
}
