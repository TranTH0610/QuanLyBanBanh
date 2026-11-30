using LoViSong.BLL.Admin.UC15_QuanLyBanh;
using LoViSong.BLL.DungChung.UC15_QuanLyBanh;
using LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.DungChung.UC15_QuanLyBanh;

/// <summary>Nhân viên chỉ đọc tồn, Admin thêm/sửa bánh và điều chỉnh tồn.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "ADMIN,NHAN_VIEN")]
[Route("api/quan-ly-banh")]
public sealed class DieuKhienQuanLyBanh : ControllerBase
{
    private readonly DichVuTraCuuTon traCuu;
    private readonly DichVuQuanLyBanh quanLy;

    /// <summary>Nhận hai dịch vụ đúng phạm vi đọc/ghi của tác nhân.</summary>
    public DieuKhienQuanLyBanh(DichVuTraCuuTon docTon, DichVuQuanLyBanh ghiBanh)
    {
        traCuu = docTon;
        quanLy = ghiBanh;
    }

    /// <summary>Đọc danh sách hoặc tìm mã bánh, lọc danh mục và tính khả dụng thật.</summary>
    [HttpGet]
    public IActionResult TraCuu(string? tuKhoa, int? maBanh, int? maDanhMuc)
    {
        return XuLy(maTaiKhoan => Ok(traCuu.TraCuu(maTaiKhoan,
            User.FindFirst("role")?.Value ?? "", tuKhoa, maBanh, maDanhMuc)));
    }

    /// <summary>Tạo bánh, tồn ban đầu và nhật ký; chỉ Admin.</summary>
    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public IActionResult ThemBanh(YeuCauThemBanh yeuCau)
    {
        return XuLy(maAdmin => Ok(new { MaBanh = quanLy.ThemBanh(maAdmin, yeuCau) }));
    }

    /// <summary>Sửa thông tin/trạng thái hiện hành, giữ nguyên đơn cũ.</summary>
    [HttpPut("{maBanh:int}")]
    [Authorize(Roles = "ADMIN")]
    public IActionResult CapNhat(int maBanh, ThongTinBanh yeuCau)
    {
        return XuLy(maAdmin =>
        {
            quanLy.CapNhat(maAdmin, maBanh, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Điều chỉnh tồn có lý do, bảo toàn lượng giữ và hai nhật ký.</summary>
    [HttpPost("{maBanh:int}/dieu-chinh-ton")]
    [Authorize(Roles = "ADMIN")]
    public IActionResult DieuChinh(int maBanh, YeuCauDieuChinhTon yeuCau)
    {
        return XuLy(maAdmin =>
        {
            quanLy.DieuChinh(maAdmin, maBanh, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Lấy danh tính từ token và chuyển lỗi an toàn, không trả thông tin SQL.</summary>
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
        catch (SqlException loi) when (loi.Number is 2601 or 2627 or 1205)
        {
            return Problem(statusCode: 409, title: "Tên bánh bị trùng hoặc dữ liệu đang được cập nhật. Vui lòng tải lại.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa xử lý được dữ liệu bánh. Vui lòng thử lại.");
        }
    }
}
