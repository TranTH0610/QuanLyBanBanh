using System.Net;
using System.Net.Http.Json;
using LoViSong.Contracts.Requests.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;

namespace LoViSong.Desktop.ApiClients.DungChung.UC01_DangNhap;

/// <summary>Gọi API UC-01 cho quản lý; không truy cập SQL Server từ Desktop.</summary>
internal sealed class KhachDangNhap : IDisposable
{
    private readonly HttpClient _mayKhach;

    public PhanHoiDangNhap? PhienHienTai { get; private set; }

    /// <summary>Tạo kết nối HTTP từ cấu hình máy hoặc nhận kết nối dùng trong kiểm tra.</summary>
    public KhachDangNhap(HttpClient? mayKhach = null)
    {
        _mayKhach = mayKhach ?? new HttpClient
        {
            BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL")
                ?? "http://127.0.0.1:5080"),
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    /// <summary>Xác thực mật khẩu qua API và chỉ giữ phiên ADMIN còn hạn trong bộ nhớ.</summary>
    public async Task<PhanHoiDangNhap> DangNhapAsync(
        string tenDangNhap,
        string matKhau,
        CancellationToken huyTacVu)
    {
        YeuCauDangNhap yeuCau = new()
        {
            TenDangNhap = tenDangNhap.Trim(),
            MatKhau = matKhau
        };

        using HttpResponseMessage phanHoi = await _mayKhach.PostAsJsonAsync(
            "/api/dang-nhap", yeuCau, huyTacVu);

        if (!phanHoi.IsSuccessStatusCode)
        {
            string thongBao = phanHoi.StatusCode switch
            {
                HttpStatusCode.BadRequest => "Vui lòng kiểm tra tên đăng nhập và mật khẩu.",
                HttpStatusCode.Unauthorized => "Tên đăng nhập hoặc mật khẩu không đúng.",
                HttpStatusCode.Forbidden => "Tài khoản đã bị khóa hoặc ngừng hoạt động.",
                HttpStatusCode.ServiceUnavailable => "Chưa thể đăng nhập. Vui lòng thử lại sau.",
                _ => "Không thể đăng nhập. Vui lòng thử lại."
            };

            throw new InvalidOperationException(thongBao);
        }

        PhanHoiDangNhap? phien = await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangNhap>(huyTacVu);
        if (phien is null || phien.MaTaiKhoan <= 0 || string.IsNullOrWhiteSpace(phien.TenDangNhap)
            || string.IsNullOrWhiteSpace(phien.MaTruyCap) || phien.HetHanLuc <= DateTimeOffset.UtcNow)
        {
            throw new InvalidOperationException("Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.");
        }

        if (phien.VaiTro != "ADMIN")
        {
            throw new InvalidOperationException(
                "Ứng dụng này dành cho quản lý. Vui lòng dùng giao diện Web của tài khoản.");
        }

        PhienHienTai = phien;
        return phien;
    }

    /// <summary>Xóa phiên trong bộ nhớ và giải phóng kết nối khi đóng ứng dụng.</summary>
    public void Dispose()
    {
        PhienHienTai = null;
        _mayKhach.Dispose();
    }
}
