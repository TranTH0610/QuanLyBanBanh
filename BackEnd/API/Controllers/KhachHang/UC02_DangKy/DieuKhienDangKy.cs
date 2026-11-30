using LoViSong.BLL.KhachHang.UC02_DangKy;
using LoViSong.Contracts.Requests.KhachHang.UC02_DangKy;
using LoViSong.Contracts.Responses.KhachHang.UC02_DangKy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC02_DangKy;

/// <summary>Đăng ký công khai cho khách hàng theo UC-02.</summary>
[ApiController]
[Controller]
[Route("api/dang-ky")]
public sealed class DieuKhienDangKy : ControllerBase
{
    private readonly DichVuDangKy _dichVuDangKy;

    /// <summary>Nhận lớp điều phối UC-02, không tự ghi SQL trong controller.</summary>
    public DieuKhienDangKy(DichVuDangKy dichVuDangKy)
    {
        _dichVuDangKy = dichVuDangKy;
    }

    /// <summary>Trả 201 khi tạo đủ tài khoản và hồ sơ; báo trùng kể cả khi hai yêu cầu chạy đồng thời.</summary>
    [AllowAnonymous]
    [HttpPost]
    public IActionResult DangKy(YeuCauDangKy yeuCau)
    {
        Response.Headers.CacheControl = "no-store";

        try
        {
            KetQuaDangKy ketQua = _dichVuDangKy.DangKy(
                yeuCau.TenDangNhap, yeuCau.MatKhau, yeuCau.HoTen, yeuCau.SoDienThoai, yeuCau.Email);

            if (ketQua.TrangThai != TrangThaiDangKy.ThanhCong)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: ketQua.TrangThai == TrangThaiDangKy.TrungTen
                        ? "Tên đăng nhập đã được sử dụng."
                        : "Số điện thoại hoặc email đã được sử dụng.");
            }

            return StatusCode(StatusCodes.Status201Created, new PhanHoiDangKy
            {
                MaTaiKhoan = ketQua.MaTaiKhoan,
                MaKhachHang = ketQua.MaKhachHang,
                TenDangNhap = ketQua.TenDangNhap
            });
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            // UNIQUE là lớp bảo vệ cuối cùng khi kiểm tra trước đó gặp yêu cầu cạnh tranh.
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tên đăng nhập, số điện thoại hoặc email đã được sử dụng.");
        }
        catch (SqlException)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Chưa thể đăng ký. Vui lòng thử lại sau.");
        }
    }
}
