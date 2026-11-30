using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LoViSong.BLL.KhachHang.UC08_TheoDoiVaHuyDon;
using LoViSong.Contracts.Requests.KhachHang.UC08_TheoDoiVaHuyDon;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC08_TheoDoiVaHuyDon;

/// <summary>Danh sách, chi tiết và hủy đơn của khách được xác thực.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "KHACH_HANG")]
[Route("api/khach-hang/don-hang")]
public sealed class DieuKhienTheoDoiVaHuyDon : ControllerBase
{
    private readonly DichVuTheoDoiVaHuyDon dichVu;

    /// <summary>Nhận dịch vụ UC-08.</summary>
    public DieuKhienTheoDoiVaHuyDon(DichVuTheoDoiVaHuyDon dichVuTheoDoi)
    {
        dichVu = dichVuTheoDoi;
    }

    /// <summary>Chỉ trả đơn thuộc chủ phiên; chưa có đơn trả danh sách trống.</summary>
    [HttpGet]
    public IActionResult XemDanhSach()
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemDanhSach(maTaiKhoan)));
    }

    /// <summary>Đọc snapshot và lịch sử sau khi xác nhận chủ sở hữu.</summary>
    [HttpGet("{maDon}")]
    public IActionResult XemChiTiet([StringLength(30, MinimumLength = 1)] string maDon)
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemChiTiet(maTaiKhoan, maDon)));
    }

    /// <summary>Chỉ hủy đơn chờ xác nhận; thành công không có nội dung và Web tải lại dữ liệu thật.</summary>
    [HttpPost("{maDon}/huy")]
    public IActionResult HuyDon([StringLength(30, MinimumLength = 1)] string maDon, YeuCauHuyDon yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.HuyDon(maTaiKhoan, maDon, yeuCau.LyDo);
            return NoContent();
        });
    }

    /// <summary>Lấy mã tài khoản từ JWT và trả lỗi phù hợp, không lộ chi tiết SQL.</summary>
    private IActionResult XuLy(Func<int, IActionResult> thaoTac)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture,
            out int maTaiKhoan) || maTaiKhoan <= 0)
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
        catch (SqlException loi) when (loi.Number == 1205)
        {
            return Problem(statusCode: 409, title: "Đơn vừa được xử lý. Vui lòng tải lại để kiểm tra trạng thái.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa tải hoặc xử lý được đơn. Vui lòng thử lại.");
        }
    }
}
