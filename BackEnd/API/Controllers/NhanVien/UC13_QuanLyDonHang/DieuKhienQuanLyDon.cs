using System.ComponentModel.DataAnnotations;
using LoViSong.BLL.NhanVien.UC13_QuanLyDonHang;
using LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.NhanVien.UC13_QuanLyDonHang;

/// <summary>UC-13 chỉ dành cho nhân viên cửa hàng; danh tính luôn lấy từ JWT.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "NHAN_VIEN")]
[Route("api/nhan-vien/don-hang")]
public sealed class DieuKhienQuanLyDon : ControllerBase
{
    private readonly DichVuQuanLyDon dichVu;

    /// <summary>Nhận dịch vụ xử lý đơn dùng chung Domain/DAL.</summary>
    public DieuKhienQuanLyDon(DichVuQuanLyDon quanLyDon)
    {
        dichVu = quanLyDon;
    }

    /// <summary>Danh sách mặc định chờ xác nhận; chuỗi trạng thái rỗng đọc tất cả.</summary>
    [HttpGet]
    public IActionResult XemDanhSach([FromQuery] string? trangThai = null, [FromQuery] string? tuKhoa = null)
    {
        string dieuKien = Request.Query.ContainsKey("trangThai") ? trangThai ?? "" : "CHO_XAC_NHAN";
        return XuLy(maTaiKhoan => Ok(dichVu.XemDanhSach(maTaiKhoan, dieuKien, tuKhoa)));
    }

    /// <summary>Đọc danh sách người giao phù hợp để phân công.</summary>
    [HttpGet("nguoi-giao")]
    public IActionResult LayNguoiGiao()
    {
        return XuLy(maTaiKhoan => Ok(dichVu.LayNguoiGiao(maTaiKhoan)));
    }

    /// <summary>Đọc lại toàn bộ thông tin hiện tại trước khi thao tác.</summary>
    [HttpGet("{maDon:int}")]
    public IActionResult XemChiTiet([Range(1, int.MaxValue)] int maDon)
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemChiTiet(maTaiKhoan, maDon)));
    }

    /// <summary>Xác nhận hoặc từ chối đơn chờ.</summary>
    [HttpPost("{maDon:int}/quyet-dinh")]
    public IActionResult QuyetDinh([Range(1, int.MaxValue)] int maDon, YeuCauQuyetDinhDon yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.QuyetDinh(maTaiKhoan, maDon, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Bắt đầu lấy bánh thành phẩm và đóng gói.</summary>
    [HttpPost("{maDon:int}/chuan-bi")]
    public IActionResult ChuanBi([Range(1, int.MaxValue)] int maDon)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.BatDauChuanBi(maTaiKhoan, maDon);
            return NoContent();
        });
    }

    /// <summary>Ghi nhận phân công và bàn giao thực tế trong cùng giao dịch.</summary>
    [HttpPost("{maDon:int}/ban-giao")]
    public IActionResult BanGiao([Range(1, int.MaxValue)] int maDon, YeuCauBanGiaoDon yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.BanGiao(maTaiKhoan, maDon, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Giao lại, xử lý trả bánh hoặc lưu hướng xử lý khi giữ trạng thái thất bại.</summary>
    [HttpPost("{maDon:int}/xu-ly-that-bai")]
    public IActionResult XuLyThatBai([Range(1, int.MaxValue)] int maDon, YeuCauXuLyGiaoThatBai yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.XuLyThatBai(maTaiKhoan, maDon, yeuCau);
            return NoContent();
        });
    }

    /// <summary>Trả lỗi theo nhánh nghiệp vụ, không lộ SQL hoặc bí mật cấu hình.</summary>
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
        catch (SqlException loi) when (loi.Number is 1205 or 2601 or 2627)
        {
            return Problem(statusCode: 409, title: "Đơn/phân công vừa thay đổi. Vui lòng tải lại trước khi xử lý tiếp.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa xử lý được dữ liệu đơn hàng. Vui lòng tải lại để kiểm tra.");
        }
    }
}
