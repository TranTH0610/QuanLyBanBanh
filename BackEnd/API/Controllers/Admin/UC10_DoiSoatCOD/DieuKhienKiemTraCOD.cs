using System.ComponentModel.DataAnnotations;
using LoViSong.API.Controllers.DungChung.UC10_DoiSoatCOD;
using LoViSong.BLL.Admin.UC10_DoiSoatCOD;
using LoViSong.Contracts.Requests.Admin.UC10_DoiSoatCOD;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoViSong.API.Controllers.Admin.UC10_DoiSoatCOD;

/// <summary>UC-10.3 chỉ Admin, phục vụ ứng dụng Windows Forms.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "ADMIN")]
[Route("api/admin/doi-soat-cod")]
public sealed class DieuKhienKiemTraCOD : DieuKhienCODCoPhien
{
    private readonly DichVuKiemTraCOD dichVu;

    /// <summary>Nhận dịch vụ kiểm tra có lưu nhật ký cùng giao dịch.</summary>
    public DieuKhienKiemTraCOD(DichVuKiemTraCOD kiemTra)
    {
        dichVu = kiemTra;
    }

    /// <summary>Chỉ lưu khi thời điểm phiên bản chưa thay đổi; không nhận trường tiền để sửa.</summary>
    [HttpPut("{maPhieuThu:int}")]
    public IActionResult KiemTra([Range(1, int.MaxValue)] int maPhieuThu, YeuCauKiemTraCOD yeuCau)
    {
        return XuLy((maTaiKhoan, vaiTro) =>
        {
            dichVu.KiemTra(maTaiKhoan, maPhieuThu, yeuCau);
            return NoContent();
        });
    }
}
