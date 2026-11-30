using System.ComponentModel.DataAnnotations;
using System.Globalization;
using LoViSong.BLL.NguoiGiaoHang.UC09_KetQuaGiaoHang;
using LoViSong.Contracts.Requests.NguoiGiaoHang.UC09_KetQuaGiaoHang;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.NguoiGiaoHang.UC09_KetQuaGiaoHang;

/// <summary>UC-09 chỉ cho người giao đã xác thực; quyền phân công được kiểm tra lại tại BLL/DAL.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "GIAO_HANG")]
[Route("api/nguoi-giao-hang/lan-giao")]
public sealed class DieuKhienKetQuaGiaoHang : ControllerBase
{
    private readonly DichVuKetQuaGiaoHang dichVu;

    /// <summary>Nhận dịch vụ xem và cập nhật kết quả giao hàng.</summary>
    public DieuKhienKetQuaGiaoHang(DichVuKetQuaGiaoHang dichVuGiaoHang)
    {
        dichVu = dichVuGiaoHang;
    }

    /// <summary>Đọc danh sách thuộc người giao trong phiên.</summary>
    [HttpGet]
    public IActionResult XemDanhSach()
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemDanhSach(maTaiKhoan)));
    }

    /// <summary>Đọc chi tiết một lần giao đúng phân công.</summary>
    [HttpGet("{maLanGiao:int}")]
    public IActionResult XemChiTiet([Range(1, int.MaxValue)] int maLanGiao)
    {
        return XuLy(maTaiKhoan => Ok(dichVu.XemChiTiet(maTaiKhoan, maLanGiao)));
    }

    /// <summary>Hoàn thành nguyên tử sau xác nhận giao thực tế và đủ COD.</summary>
    [HttpPost("{maLanGiao:int}/thanh-cong")]
    public IActionResult ThanhCong([Range(1, int.MaxValue)] int maLanGiao, YeuCauGiaoThanhCong yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.XacNhanThanhCong(maTaiKhoan, maLanGiao, yeuCau.SoTienThu!.Value, yeuCau.DaGiaoVaThuTien);
            return NoContent();
        });
    }

    /// <summary>Báo thất bại và giữ nguyên tồn/COD để nhân viên xử lý tiếp ở UC-13.</summary>
    [HttpPost("{maLanGiao:int}/that-bai")]
    public IActionResult ThatBai([Range(1, int.MaxValue)] int maLanGiao, YeuCauGiaoThatBai yeuCau)
    {
        return XuLy(maTaiKhoan =>
        {
            dichVu.BaoThatBai(maTaiKhoan, maLanGiao, yeuCau.LyDo);
            return NoContent();
        });
    }

    /// <summary>Lấy tài khoản từ JWT và trả lỗi an toàn, không lộ SQL/bí mật.</summary>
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
        catch (SqlException loi) when (loi.Number is 1205 or 2601 or 2627)
        {
            return Problem(statusCode: 409, title: "Lần giao vừa được xử lý. Vui lòng tải lại để kiểm tra kết quả.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa xử lý được dữ liệu giao hàng. Vui lòng tải lại để kiểm tra.");
        }
    }
}
