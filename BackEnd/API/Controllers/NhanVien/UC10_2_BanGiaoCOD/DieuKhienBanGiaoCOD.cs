using System.ComponentModel.DataAnnotations;
using LoViSong.API.Controllers.DungChung.UC10_DoiSoatCOD;
using LoViSong.BLL.NhanVien.UC10_2_BanGiaoCOD;
using LoViSong.Contracts.Requests.NhanVien.UC10_2_BanGiaoCOD;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoViSong.API.Controllers.NhanVien.UC10_2_BanGiaoCOD;

/// <summary>UC-10.2 chỉ nhân viên nhận tiền; Admin không mặc định có quyền này.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "NHAN_VIEN")]
[Route("api/nhan-vien/ban-giao-cod")]
public sealed class DieuKhienBanGiaoCOD : DieuKhienCODCoPhien
{
    private readonly DichVuBanGiaoCOD dichVu;

    /// <summary>Nhận dịch vụ ghi số thực nhận.</summary>
    public DieuKhienBanGiaoCOD(DichVuBanGiaoCOD banGiao)
    {
        dichVu = banGiao;
    }

    /// <summary>Ghi một lần và yêu cầu Web tải lại dữ liệu thật sau thành công.</summary>
    [HttpPost("{maPhieuThu:int}")]
    public IActionResult GhiNhan([Range(1, int.MaxValue)] int maPhieuThu, YeuCauBanGiaoCOD yeuCau)
    {
        return XuLy((maTaiKhoan, vaiTro) =>
        {
            dichVu.GhiNhan(maTaiKhoan, maPhieuThu, yeuCau.SoTienBanGiao!.Value, yeuCau.DaNhanTien);
            return NoContent();
        });
    }
}
