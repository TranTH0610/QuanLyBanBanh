using LoViSong.API.Authorization;
using LoViSong.BLL.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Requests.DungChung.UC01_DangNhap;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.DungChung.UC01_DangNhap;

/// <summary>Cung cấp điểm đăng nhập dùng chung cho các tác nhân của hệ thống.</summary>
[ApiController]
[Controller]
[Route("api/dang-nhap")]
public sealed class DieuKhienDangNhap : ControllerBase
{
    private readonly DichVuDangNhap _dichVuDangNhap;
    private readonly BoTaoPhienDangNhap _boTaoPhien;

    /// <summary>Nhận dịch vụ xác thực và bộ tạo phiên từ hệ thống.</summary>
    public DieuKhienDangNhap(DichVuDangNhap dichVuDangNhap, BoTaoPhienDangNhap boTaoPhien)
    {
        _dichVuDangNhap = dichVuDangNhap;
        _boTaoPhien = boTaoPhien;
    }

    /// <summary>Xác thực UC-01; không trả giá trị băm hoặc thông tin kết nối trong phản hồi.</summary>
    [AllowAnonymous]
    [HttpPost]
    public IActionResult DangNhap(YeuCauDangNhap yeuCau)
    {
        Response.Headers.CacheControl = "no-store";

        try
        {
            KetQuaDangNhap ketQua = _dichVuDangNhap.DangNhap(
                yeuCau.TenDangNhap, yeuCau.MatKhau);

            return ketQua.TrangThai switch
            {
                TrangThaiDangNhap.ThanhCong => Ok(_boTaoPhien.TaoPhien(ketQua.TaiKhoan!)),
                TrangThaiDangNhap.KhongHoatDong => Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Tài khoản đã bị khóa hoặc ngừng hoạt động."),
                _ => Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Tên đăng nhập hoặc mật khẩu không đúng.")
            };
        }
        catch (SqlException)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Chưa thể đăng nhập. Vui lòng thử lại sau.");
        }
    }
}
