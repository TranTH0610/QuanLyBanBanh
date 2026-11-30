using LoViSong.BLL.Admin.UC12_BaoCaoThongKe;
using LoViSong.Contracts.Requests.Admin.UC12_BaoCaoThongKe;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.Admin.UC12_BaoCaoThongKe;

/// <summary>API báo cáo chỉ đọc dành cho Windows Forms Admin.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "ADMIN")]
[Route("api/admin/bao-cao")]
public sealed class DieuKhienBaoCao : ControllerBase
{
    private readonly DichVuBaoCao dichVu;

    /// <summary>Nhận dịch vụ tổng hợp ba báo cáo.</summary>
    public DieuKhienBaoCao(DichVuBaoCao baoCao)
    {
        dichVu = baoCao;
    }

    /// <summary>Đọc ba báo cáo cùng khoảng thời gian; không ghi database.</summary>
    [HttpGet]
    public IActionResult XemBaoCao([FromQuery] YeuCauBaoCao yeuCau)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int maAdmin) || maAdmin <= 0)
        {
            return Unauthorized();
        }

        try
        {
            return Ok(dichVu.XemBaoCao(maAdmin, yeuCau));
        }
        catch (ArgumentException loi)
        {
            return Problem(statusCode: 400, title: loi.Message);
        }
        catch (UnauthorizedAccessException loi)
        {
            return Problem(statusCode: 403, title: loi.Message);
        }
        catch (OverflowException)
        {
            return Problem(statusCode: 400, title: "Số liệu vượt giới hạn. Vui lòng chọn khoảng ngày ngắn hơn.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa đọc được dữ liệu báo cáo. Vui lòng thử lại.");
        }
    }
}
