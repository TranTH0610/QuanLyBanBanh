using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;

namespace LoViSong.Desktop.ApiClients.Admin.UC15_QuanLyBanh;

/// <summary>Client UC-15 chỉ truy cập API bằng phiên Admin.</summary>
internal sealed class KhachQuanLyBanh : IDisposable
{
    private readonly PhanHoiDangNhap? phien;
    private readonly HttpClient mayKhach;

    /// <summary>Nhận phiên trong bộ nhớ và cấu hình API hiện có.</summary>
    public KhachQuanLyBanh(PhanHoiDangNhap? phienDangNhap)
    {
        phien = phienDangNhap;
        mayKhach = new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL") ?? "http://127.0.0.1:5080"),
            Timeout = TimeSpan.FromSeconds(12)
        };
    }

    /// <summary>Tải danh sách và danh mục thật; có thể đọc riêng một bánh trước khi sửa.</summary>
    public async Task<PhanHoiDanhSachQuanLyBanh> TraCuuAsync(string tuKhoa, int? maBanh, CancellationToken huy)
    {
        string duongDan = "?tuKhoa=" + Uri.EscapeDataString(tuKhoa);
        if (maBanh.HasValue) duongDan += "&maBanh=" + maBanh.Value;
        return await GuiAsync<PhanHoiDanhSachQuanLyBanh>(HttpMethod.Get, duongDan, null, huy)
            ?? throw new InvalidOperationException("Không đọc được dữ liệu bánh.");
    }

    /// <summary>Tạo bánh và tồn ban đầu bằng một yêu cầu.</summary>
    public async Task ThemAsync(YeuCauThemBanh yeuCau, CancellationToken huy)
    {
        await GuiAsync<object>(HttpMethod.Post, "", yeuCau, huy);
    }

    /// <summary>Lưu thông tin/trạng thái kinh doanh, không thay tồn hoặc đơn cũ.</summary>
    public async Task CapNhatAsync(int maBanh, ThongTinBanh yeuCau, CancellationToken huy)
    {
        await GuiAsync<object>(HttpMethod.Put, "/" + maBanh, yeuCau, huy);
    }

    /// <summary>Gửi lượng tăng/giảm và lý do đến BackEnd kiểm tra/ghi nhật ký.</summary>
    public async Task DieuChinhAsync(int maBanh, YeuCauDieuChinhTon yeuCau, CancellationToken huy)
    {
        await GuiAsync<object>(HttpMethod.Post, "/" + maBanh + "/dieu-chinh-ton", yeuCau, huy);
    }
    /// <summary>Gắn token, đọc lỗi an toàn và giữ nguyên mã HTTP cho xử lý xung đột.</summary>
    private async Task<T?> GuiAsync<T>(HttpMethod phuongThuc, string duongDan, object? duLieu, CancellationToken huy)
    {
        if (phien?.VaiTro != "ADMIN" || phien.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new UnauthorizedAccessException("Vui lòng đăng nhập lại bằng tài khoản Admin.");
        }

        using HttpRequestMessage yeuCau = new(phuongThuc, "/api/quan-ly-banh" + duongDan);
        yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", phien.MaTruyCap);
        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }

        using var phanHoi = await mayKhach.SendAsync(yeuCau, huy);
        if (!phanHoi.IsSuccessStatusCode)
        {
            string thongBao = "Chưa xử lý được dữ liệu bánh. Vui lòng tải lại.";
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
