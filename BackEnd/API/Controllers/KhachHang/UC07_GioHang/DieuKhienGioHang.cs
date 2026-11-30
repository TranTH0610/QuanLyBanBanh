using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LoViSong.BLL.KhachHang.UC07_GioHang;
using LoViSong.Contracts.Requests.KhachHang.UC07_GioHang;
using LoViSong.Contracts.Responses.KhachHang.UC07_GioHang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC07_GioHang;

/// <summary>Chỉ khách hàng được thao tác giỏ của chính tài khoản trong phiên.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "KHACH_HANG")]
[Route("api/khach-hang/gio-hang")]
public sealed class DieuKhienGioHang : ControllerBase
{
    private readonly DichVuGioHang dichVu;

    /// <summary>Nhận dịch vụ giỏ dùng chung cho các thao tác.</summary>
    public DieuKhienGioHang(DichVuGioHang dichVuGioHang)
    {
        dichVu = dichVuGioHang;
    }

    /// <summary>Xem giỏ và tổng tạm tính, không làm thay đổi dữ liệu.</summary>
    [HttpGet]
    public IActionResult XemGio()
    {
        return XuLy(dichVu.XemGio);
    }

    /// <summary>Thêm bánh bằng mã và số lượng; giá luôn do BackEnd xác định.</summary>
    [HttpPost("muc")]
    public IActionResult ThemBanh(YeuCauThemBanhVaoGio yeuCau)
    {
        return XuLy(maTaiKhoan => dichVu.ThemBanh(maTaiKhoan, yeuCau.MaBanh, yeuCau.SoLuong));
    }

    /// <summary>Đặt số lượng mới cho một mục của chủ phiên.</summary>
    [HttpPut("muc/{maBanh:int}")]
    public IActionResult DoiSoLuong([Range(1, int.MaxValue)] int maBanh, YeuCauSoLuongGioHang yeuCau)
    {
        return XuLy(maTaiKhoan => dichVu.DoiSoLuong(maTaiKhoan, maBanh, yeuCau.SoLuong));
    }

    /// <summary>Xóa một mục giỏ, không xóa bánh hoặc giữ/trả tồn.</summary>
    [HttpDelete("muc/{maBanh:int}")]
    public IActionResult XoaBanh([Range(1, int.MaxValue)] int maBanh)
    {
        return XuLy(maTaiKhoan => dichVu.XoaBanh(maTaiKhoan, maBanh));
    }

    /// <summary>Đọc danh tính từ JWT và trả lỗi nghiệp vụ, không tiết lộ SQL hoặc bí mật.</summary>
    private IActionResult XuLy(Func<int, PhanHoiGioHang> thaoTac)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None,
            CultureInfo.InvariantCulture, out int maTaiKhoan) || maTaiKhoan <= 0)
        {
            return Unauthorized();
        }

        try
        {
            return Ok(thaoTac(maTaiKhoan));
        }
        catch (KeyNotFoundException loi)
        {
            return Problem(statusCode: 404, title: loi.Message);
        }
        catch (UnauthorizedAccessException loi)
        {
            return Problem(statusCode: 403, title: loi.Message);
        }
        catch (ArgumentException loi)
        {
            return Problem(statusCode: 400, title: loi.Message);
        }
        catch (InvalidOperationException loi)
        {
            return Problem(statusCode: 409, title: loi.Message);
        }
        catch (SqlException loi) when (loi.Number == 51007)
        {
            return Problem(statusCode: 409, title: "Số lượng bánh khả dụng không đủ hoặc bánh đã ngừng bán.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa thể xử lý giỏ hàng. Vui lòng thử lại.");
        }
    }
}
