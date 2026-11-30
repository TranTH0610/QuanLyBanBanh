using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LoViSong.BLL.KhachHang.UC06_DatBanh;
using LoViSong.Contracts.Requests.KhachHang.UC06_DatBanh;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC06_DatBanh;

/// <summary>UC-06 dành cho khách đăng nhập; quyền và giá đều được kiểm tra tại BackEnd.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "KHACH_HANG")]
[Route("api/khach-hang/dat-banh")]
public sealed class DieuKhienDatBanh : ControllerBase
{
    private readonly DichVuDatBanh dichVu;

    /// <summary>Nhận dịch vụ đặt đơn và giữ tồn.</summary>
    public DieuKhienDatBanh(DichVuDatBanh datBanh)
    {
        dichVu = datBanh;
    }

    /// <summary>Đọc giá mới nhất/phí giao để khách xác nhận; không giữ hàng.</summary>
    [HttpGet("xem-truoc")]
    public IActionResult XemTruoc()
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemTruoc(maTaiKhoan)));
    }

    /// <summary>Giữ tồn và tạo đơn nguyên tử; gửi lại cùng mã xác nhận trả chính đơn đã tạo.</summary>
    [HttpPost]
    public IActionResult DatBanh(YeuCauDatBanh yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            var ketQua = dichVu.DatBanh(maTaiKhoan, yeuCau);
            return Created("/api/khach-hang/dat-banh/ket-qua/" + ketQua.MaDon, ketQua);
        });
    }

    /// <summary>Tải lại xác nhận của đúng khách; không cung cấp danh sách hoặc hủy đơn UC-08.</summary>
    [HttpGet("ket-qua/{maDon}")]
    public IActionResult XemKetQua([StringLength(30, MinimumLength = 3)] string maDon)
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemKetQua(maTaiKhoan, maDon)));
    }

    /// <summary>Lấy chủ đơn từ JWT và ánh xạ lỗi, không trả chi tiết SQL hoặc bí mật.</summary>
    private IActionResult XuLy(Func<int, IActionResult> thaoTac)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int maTaiKhoan) || maTaiKhoan <= 0)
        {
            return Unauthorized();
        }

        try
        {
            return thaoTac(maTaiKhoan);
        }
        catch (ArgumentException loi)
        {
            return Problem(statusCode: 400, title: loi.Message);
        }
        catch (UnauthorizedAccessException loi)
        {
            return Problem(statusCode: 403, title: loi.Message);
        }
        catch (KeyNotFoundException loi)
        {
            return Problem(statusCode: 404, title: loi.Message);
        }
        catch (InvalidOperationException loi)
        {
            return Problem(statusCode: 409, title: loi.Message);
        }
        catch (SqlException loi) when (loi.Number is 1205 or 2601 or 2627)
        {
            return Problem(statusCode: 409, title: "Dữ liệu vừa thay đổi. Vui lòng kiểm tra lại trước khi thử tiếp.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa thể đặt bánh. Vui lòng thử lại với cùng yêu cầu.");
        }
    }
}
