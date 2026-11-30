using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;

namespace LoViSong.Desktop.ApiClients.Admin.UC11_QuanLyNhanVien;

/// <summary>Client UC-11; chỉ dùng API, không truy cập SQL từ Desktop.</summary>
internal sealed class KhachQuanLyNhanVien : IDisposable
{
    private readonly PhanHoiDangNhap? phien;
    private readonly HttpClient mayKhach;

    /// <summary>Nhận phiên Admin trong bộ nhớ.</summary>
    public KhachQuanLyNhanVien(PhanHoiDangNhap? phienDangNhap)
    {
        phien = phienDangNhap;
        mayKhach = new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL") ?? "http://127.0.0.1:5080"),
            Timeout = TimeSpan.FromSeconds(12)
        };
    }

    /// <summary>Tra cứu nhân viên theo từ khóa.</summary>
    public async Task<List<PhanHoiNhanVien>> LayDanhSachAsync(string tuKhoa, CancellationToken huy)
    {
        return await GuiAsync<List<PhanHoiNhanVien>>(HttpMethod.Get,
            "/api/admin/nhan-vien?tuKhoa=" + Uri.EscapeDataString(tuKhoa), null, huy) ?? new();
    }

    /// <summary>Đọc thông tin mới nhất trước khi sửa hoặc khóa.</summary>
    public async Task<PhanHoiNhanVien> XemChiTietAsync(int maNhanVien, CancellationToken huy)
    {
        return await GuiAsync<PhanHoiNhanVien>(HttpMethod.Get, "/api/admin/nhan-vien/" + maNhanVien, null, huy)
            ?? throw new InvalidOperationException("Không đọc được hồ sơ nhân viên.");
    }

    /// <summary>Cấp tài khoản nhân viên qua API.</summary>
    public async Task<PhanHoiNhanVien> TaoMoiAsync(YeuCauTaoNhanVien yeuCau, CancellationToken huy)
    {
        return await GuiAsync<PhanHoiNhanVien>(HttpMethod.Post, "/api/admin/nhan-vien", yeuCau, huy)
            ?? throw new InvalidOperationException("Không đọc được kết quả tạo nhân viên.");
    }

    /// <summary>Lưu hồ sơ, vai trò và trạng thái khóa/mở.</summary>
    public async Task CapNhatAsync(int maNhanVien, YeuCauCapNhatNhanVien yeuCau, CancellationToken huy)
    {
        await GuiAsync<object>(HttpMethod.Put, "/api/admin/nhan-vien/" + maNhanVien, yeuCau, huy);
    }

    /// <summary>Gửi token theo yêu cầu và đọc thông báo API an toàn.</summary>
    private async Task<T?> GuiAsync<T>(HttpMethod phuongThuc, string duongDan, object? duLieu, CancellationToken huy)
    {
        if (phien?.VaiTro != "ADMIN" || phien.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new UnauthorizedAccessException("Vui lòng đăng nhập lại bằng tài khoản Admin.");
        }

        using HttpRequestMessage yeuCau = new(phuongThuc, duongDan);
        yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }
        using HttpResponseMessage phanHoi = await mayKhach.SendAsync(yeuCau, huy);
        if (!phanHoi.IsSuccessStatusCode)
        {
            string thongBao = "Không xử lý được dữ liệu nhân viên. Vui lòng tải lại.";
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
                // Không hiển thị phản hồi ngoài JSON của máy chủ.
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
