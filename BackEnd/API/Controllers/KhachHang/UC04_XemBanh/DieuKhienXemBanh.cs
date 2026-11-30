using System.ComponentModel.DataAnnotations;
using LoViSong.BLL.KhachHang.UC04_XemBanh;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC04_XemBanh;

/// <summary>API công khai của UC-04, chỉ đọc và không yêu cầu đăng nhập.</summary>
[ApiController]
[Controller]
[AllowAnonymous]
[Route("api/banh")]
public sealed class DieuKhienXemBanh : ControllerBase
{
    private readonly DichVuXemBanh dichVuXemBanh;

    /// <summary>Nhận lớp điều phối xem bánh dùng chung.</summary>
    public DieuKhienXemBanh(DichVuXemBanh dichVu)
    {
        dichVuXemBanh = dichVu;
    }

    /// <summary>UC-04.1: trả danh sách thật, bao gồm danh sách rỗng khi chưa có bánh.</summary>
    [HttpGet]
    public IActionResult XemDanhSach()
    {
        return XuLyTruyVan(() => Ok(dichVuXemBanh.XemDanhSach()));
    }

    /// <summary>UC-04.2: báo không khả dụng nếu bánh không tồn tại hoặc đã ngừng kinh doanh.</summary>
    [HttpGet("{maBanh}")]
    public IActionResult XemChiTiet([Range(1, int.MaxValue)] int maBanh)
    {
        return XuLyTruyVan(() =>
        {
            PhanHoiBanh? banh = dichVuXemBanh.XemChiTiet(maBanh);
            if (banh is null)
            {
                return Problem(statusCode: 404, title: "Bánh hiện không khả dụng. Vui lòng chọn bánh khác.");
            }

            return Ok(banh);
        });
    }

    /// <summary>Xử lý lỗi đọc chung và không cache trạng thái tồn, không trả chi tiết lỗi SQL.</summary>
    private IActionResult XuLyTruyVan(Func<IActionResult> truyVan)
    {
        Response.Headers.CacheControl = "no-store";
        try
        {
            return truyVan();
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa thể tải thông tin bánh. Vui lòng thử lại sau.");
        }
    }
}
