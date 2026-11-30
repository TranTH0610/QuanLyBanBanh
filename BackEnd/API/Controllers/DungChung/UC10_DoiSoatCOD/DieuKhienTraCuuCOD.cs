using System.ComponentModel.DataAnnotations;
using LoViSong.BLL.DungChung.UC10_DoiSoatCOD;
using LoViSong.Contracts.Requests.DungChung.UC10_DoiSoatCOD;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoViSong.API.Controllers.DungChung.UC10_DoiSoatCOD;

/// <summary>UC-10.1 dùng chung cho nhân viên Web và Admin WinForms.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "NHAN_VIEN,ADMIN")]
[Route("api/doi-soat-cod")]
public sealed class DieuKhienTraCuuCOD : DieuKhienCODCoPhien
{
    private readonly DichVuTraCuuCOD dichVu;

    /// <summary>Nhận dịch vụ tra cứu dùng chung.</summary>
    public DieuKhienTraCuuCOD(DichVuTraCuuCOD traCuu)
    {
        dichVu = traCuu;
    }

    /// <summary>Tra cứu có lọc, chưa có khoản phù hợp trả danh sách trống.</summary>
    [HttpGet]
    public IActionResult TraCuu([FromQuery] YeuCauTraCuuCOD yeuCau)
    {
        return XuLy((maTaiKhoan, vaiTro) => Ok(dichVu.TraCuu(maTaiKhoan, vaiTro, yeuCau)));
    }

    /// <summary>Đọc chi tiết khoản COD; chỉ Admin được nhận lịch sử nhật ký kiểm tra.</summary>
    [HttpGet("{maPhieuThu:int}")]
    public IActionResult XemChiTiet([Range(1, int.MaxValue)] int maPhieuThu)
    {
        return XuLy((maTaiKhoan, vaiTro) => Ok(dichVu.XemChiTiet(maTaiKhoan, vaiTro, maPhieuThu)));
    }
}
