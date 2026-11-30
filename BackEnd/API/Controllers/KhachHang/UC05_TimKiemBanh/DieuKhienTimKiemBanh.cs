using LoViSong.BLL.KhachHang.UC05_TimKiemBanh;
using LoViSong.Contracts.Requests.KhachHang.UC05_TimKiemBanh;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC05_TimKiemBanh;

/// <summary>UC-05 tìm tên/lọc danh mục không cần đăng nhập, không thay dữ liệu bánh.</summary>
[ApiController]
[Controller]
[AllowAnonymous]
[Route("api/banh/tim-kiem")]
public sealed class DieuKhienTimKiemBanh : ControllerBase
{
    private readonly DichVuTimKiemBanh dichVu;

    /// <summary>Nhận lớp điều phối UC-05.</summary>
    public DieuKhienTimKiemBanh(DichVuTimKiemBanh timKiemBanh)
    {
        dichVu = timKiemBanh;
    }

    /// <summary>Trả danh sách phù hợp và toàn bộ danh mục hoạt động để có thể đổi/bỏ bộ lọc.</summary>
    [HttpGet]
    public IActionResult TimKiem([FromQuery] YeuCauTimKiemBanh yeuCau)
    {
        Response.Headers.CacheControl = "no-store";
        try
        {
            return Ok(dichVu.TimKiem(yeuCau.TuKhoa ?? string.Empty, yeuCau.MaDanhMuc));
        }
        catch (ArgumentException loi)
        {
            return Problem(statusCode: 400, title: loi.Message);
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa thể tìm kiếm bánh. Vui lòng thử lại.");
        }
    }
}
