using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.DungChung.UC10_DoiSoatCOD;

/// <summary>Dùng chung lấy phiên và ánh xạ lỗi cho ba controller UC-10.</summary>
public abstract class DieuKhienCODCoPhien : ControllerBase
{
    /// <summary>Lấy tài khoản/vai trò từ JWT; không nhận danh tính do form tự gán.</summary>
    protected IActionResult XuLy(Func<int, string, IActionResult> thaoTac)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, NumberStyles.None, CultureInfo.InvariantCulture,
            out int maTaiKhoan) || maTaiKhoan <= 0)
        {
            return Unauthorized();
        }

        try
        {
            return thaoTac(maTaiKhoan, User.FindFirst("role")?.Value ?? string.Empty);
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
            return Problem(statusCode: 409, title: "Khoản COD vừa được xử lý. Vui lòng tải lại dữ liệu.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa xử lý được dữ liệu COD. Vui lòng tải lại để kiểm tra.");
        }
    }
}
