using LoViSong.BLL.Admin.UC14_QuanLyKhachHang;
using LoViSong.BLL.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Requests.Admin.UC14_QuanLyKhachHang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.DungChung.UC14_QuanLyKhachHang;

/// <summary>Nhân viên/Admin tra cứu; chỉ Admin được khóa/mở khách hàng.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "ADMIN,NHAN_VIEN")]
[Route("api/quan-ly-khach-hang")]
public sealed class DieuKhienQuanLyKhachHang : ControllerBase
{
    private readonly DichVuTraCuuKhachHang traCuu;
    private readonly DichVuKhoaMoKhachHang khoaMo;

    /// <summary>Nhận các dịch vụ UC-14 đã kiểm tra quyền thực tế.</summary>
    public DieuKhienQuanLyKhachHang(DichVuTraCuuKhachHang dichVuTraCuu, DichVuKhoaMoKhachHang dichVuKhoaMo)
    {
        traCuu = dichVuTraCuu;
        khoaMo = dichVuKhoaMo;
    }

    /// <summary>Tìm theo tên, điện thoại hoặc mã; từ khóa trống trả danh sách mặc định.</summary>
    [HttpGet]
    public IActionResult TimKiem([FromQuery] string? tuKhoa)
    {
        return XuLy(maTaiKhoan => Ok(traCuu.TimKiem(maTaiKhoan, User.FindFirst("role")?.Value ?? "", tuKhoa)));
    }

    /// <summary>Đọc hồ sơ và toàn bộ lịch sử đơn của khách được chọn.</summary>
    [HttpGet("{maKhachHang:int}")]
    public IActionResult XemHoSo(int maKhachHang)
    {
        return XuLy(maTaiKhoan => Ok(traCuu.XemHoSo(maTaiKhoan, User.FindFirst("role")?.Value ?? "", maKhachHang)));
    }

    /// <summary>Đổi trạng thái có kiểm tra trạng thái đã đọc và ghi nhật ký cùng giao dịch.</summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPut("{maKhachHang:int}/trang-thai")]
    public IActionResult DoiTrangThai(int maKhachHang, YeuCauKhoaMoKhachHang yeuCau)
    {
        return XuLy(maAdmin =>
        {
            khoaMo.DoiTrangThai(maAdmin, maKhachHang, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Chỉ lấy danh tính từ token; trả lỗi nghiệp vụ, không lộ thông tin SQL.</summary>
    private IActionResult XuLy(Func<int, IActionResult> thaoTac)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int maTaiKhoan) || maTaiKhoan <= 0)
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
            return Problem(statusCode: 409, title: "Dữ liệu đang được cập nhật. Vui lòng tải lại hồ sơ.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa xử lý được dữ liệu khách hàng. Vui lòng thử lại.");
        }
    }
}
