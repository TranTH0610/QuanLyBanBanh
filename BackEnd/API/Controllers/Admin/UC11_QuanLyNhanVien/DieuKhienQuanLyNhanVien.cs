using System.ComponentModel.DataAnnotations;
using LoViSong.BLL.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.Admin.UC11_QuanLyNhanVien;

/// <summary>API UC-11 dành riêng Admin; danh tính lấy từ phiên, không nhận từ form.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "ADMIN")]
[Route("api/admin/nhan-vien")]
public sealed class DieuKhienQuanLyNhanVien : ControllerBase
{
    private readonly DichVuQuanLyNhanVien dichVu;

    /// <summary>Nhận dịch vụ quản lý nhân viên.</summary>
    public DieuKhienQuanLyNhanVien(DichVuQuanLyNhanVien quanLy)
    {
        dichVu = quanLy;
    }

    /// <summary>UC-11.1: tra cứu danh sách theo tên, điện thoại hoặc tài khoản.</summary>
    [HttpGet]
    public IActionResult LayDanhSach([FromQuery] string? tuKhoa)
    {
        return XuLy(maAdmin => Ok(dichVu.LayDanhSach(maAdmin, tuKhoa)));
    }

    /// <summary>Đọc thông tin hiện tại trước khi sửa hoặc xác nhận khóa.</summary>
    [HttpGet("{maNhanVien:int}")]
    public IActionResult XemChiTiet([Range(1, int.MaxValue)] int maNhanVien)
    {
        return XuLy(maAdmin => Ok(dichVu.XemChiTiet(maAdmin, maNhanVien)));
    }

    /// <summary>UC-11.2: tạo hồ sơ/tài khoản/nhật ký cùng giao dịch.</summary>
    [HttpPost]
    public IActionResult TaoMoi(YeuCauTaoNhanVien yeuCau)
    {
        return XuLy(maAdmin => Ok(dichVu.TaoMoi(maAdmin, yeuCau)));
    }

    /// <summary>UC-11.3: cập nhật hồ sơ, vai trò và khóa/mở theo yêu cầu.</summary>
    [HttpPut("{maNhanVien:int}")]
    public IActionResult CapNhat([Range(1, int.MaxValue)] int maNhanVien, YeuCauCapNhatNhanVien yeuCau)
    {
        return XuLy(maAdmin =>
        {
            dichVu.CapNhat(maAdmin, maNhanVien, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Ánh xạ lỗi an toàn, không đưa nội dung SQL hoặc mật khẩu ra giao diện.</summary>
    private IActionResult XuLy(Func<int, IActionResult> thaoTac)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value, out int maAdmin) || maAdmin <= 0)
        {
            return Unauthorized();
        }

        try
        {
            return thaoTac(maAdmin);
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
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            return Problem(statusCode: 409, title: "Tên đăng nhập hoặc số điện thoại đã tồn tại.");
        }
        catch (SqlException loi) when (loi.Number == 1205)
        {
            return Problem(statusCode: 409, title: "Dữ liệu đang được xử lý. Vui lòng tải lại trước khi thử tiếp.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa xử lý được dữ liệu nhân viên. Vui lòng thử lại sau.");
        }
    }
}
