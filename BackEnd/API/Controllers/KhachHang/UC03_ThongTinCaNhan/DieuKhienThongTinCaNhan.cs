using System.Globalization;
using LoViSong.BLL.KhachHang.UC03_ThongTinCaNhan;
using LoViSong.Contracts.Requests.KhachHang.UC03_ThongTinCaNhan;
using LoViSong.Contracts.Responses.KhachHang.UC03_ThongTinCaNhan;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LoViSong.API.Controllers.KhachHang.UC03_ThongTinCaNhan;

/// <summary>UC-03 chỉ thao tác hồ sơ của chủ phiên; không nhận mã khách hàng làm chủ sở hữu.</summary>
[ApiController]
[Controller]
[Authorize(Roles = "KHACH_HANG")]
[Route("api/khach-hang/thong-tin-ca-nhan")]
public sealed class DieuKhienThongTinCaNhan : ControllerBase
{
    private readonly DichVuThongTinCaNhan _dichVu;

    /// <summary>Nhận lớp điều phối UC-03 từ hệ thống.</summary>
    public DieuKhienThongTinCaNhan(DichVuThongTinCaNhan dichVu)
    {
        _dichVu = dichVu;
    }

    /// <summary>Đọc hồ sơ và địa chỉ của tài khoản trong JWT hợp lệ.</summary>
    [HttpGet]
    public IActionResult XemThongTin()
    {
        return XuLyYeuCau(_dichVu.XemThongTin);
    }

    /// <summary>UC-03.2: cập nhật liên hệ rồi địa chỉ đang chọn trong cùng giao dịch.</summary>
    [HttpPut]
    public IActionResult CapNhatHoSo(YeuCauCapNhatHoSo yeuCau)
    {
        return XuLyYeuCau(maTaiKhoan => _dichVu.CapNhatHoSo(
            maTaiKhoan, yeuCau.HoTen, yeuCau.SoDienThoai, yeuCau.Email,
            yeuCau.DiaChi?.MaDiaChi, yeuCau.DiaChi?.NguoiNhan, yeuCau.DiaChi?.SoDienThoaiNhan,
            yeuCau.DiaChi?.DiaChiDayDu, yeuCau.DiaChi?.DatLamMacDinh ?? false));
    }

    /// <summary>Thêm địa chỉ vào hồ sơ của chủ phiên theo phần mở rộng được người dùng chấp thuận.</summary>
    [HttpPost("dia-chi")]
    public IActionResult ThemDiaChi(YeuCauLuuDiaChi yeuCau)
    {
        return XuLyYeuCau(maTaiKhoan => _dichVu.ThemDiaChi(
            maTaiKhoan, yeuCau.NguoiNhan, yeuCau.SoDienThoaiNhan,
            yeuCau.DiaChiDayDu, yeuCau.DatLamMacDinh), taoMoi: true);
    }

    /// <summary>Sửa địa chỉ được chọn; BLL xác nhận nó thuộc hồ sơ của chủ phiên.</summary>
    [HttpPut("dia-chi/{maDiaChi:int}")]
    public IActionResult CapNhatDiaChi(int maDiaChi, YeuCauLuuDiaChi yeuCau)
    {
        return XuLyYeuCau(maTaiKhoan => _dichVu.CapNhatDiaChi(
            maTaiKhoan, maDiaChi, yeuCau.NguoiNhan, yeuCau.SoDienThoaiNhan,
            yeuCau.DiaChiDayDu, yeuCau.DatLamMacDinh));
    }

    /// <summary>Đọc danh tính từ JWT và xử lý lỗi chung, không tiết lộ dữ liệu SQL hoặc bí mật.</summary>
    private IActionResult XuLyYeuCau(Func<int, KetQuaThongTinCaNhan> thaoTac, bool taoMoi = false)
    {
        Response.Headers.CacheControl = "no-store";
        if (!int.TryParse(User.FindFirst("sub")?.Value,
            NumberStyles.None, CultureInfo.InvariantCulture, out int maTaiKhoan) || maTaiKhoan <= 0)
        {
            return Unauthorized();
        }

        try
        {
            KetQuaThongTinCaNhan ketQua = thaoTac(maTaiKhoan);
            if (ketQua.TrangThai == TrangThaiThongTinCaNhan.KhongTimThay)
            {
                return Problem(statusCode: 404, title: "Không tìm thấy hồ sơ hoặc địa chỉ của bạn.");
            }

            if (ketQua.TrangThai == TrangThaiThongTinCaNhan.KhongDuocPhep)
            {
                return Problem(statusCode: 403, title: "Hồ sơ của bạn đang bị khóa.");
            }

            return StatusCode(taoMoi ? 201 : 200, TaoPhanHoi(ketQua));
        }
        catch (SqlException loi) when (loi.Number is 2601 or 2627)
        {
            return Problem(statusCode: 409, title: "Số điện thoại hoặc email đã được sử dụng.");
        }
        catch (SqlException)
        {
            return Problem(statusCode: 503, title: "Chưa thể xử lý thông tin cá nhân. Vui lòng thử lại sau.");
        }
        catch (InvalidOperationException)
        {
            return Problem(statusCode: 409, title: "Thông tin đã thay đổi. Vui lòng tải lại hồ sơ.");
        }
    }

    /// <summary>Chuyển lớp nghiệp vụ thành dữ liệu trả về, không đưa phương thức hoặc phụ thuộc ra API.</summary>
    private static PhanHoiThongTinCaNhan TaoPhanHoi(KetQuaThongTinCaNhan ketQua)
    {
        return new PhanHoiThongTinCaNhan
        {
            MaKhachHang = ketQua.HoSo!.MaKhachHang,
            HoTen = ketQua.HoSo.HoTen,
            SoDienThoai = ketQua.HoSo.SoDienThoai,
            Email = ketQua.HoSo.Email,
            CacDiaChi = ketQua.CacDiaChi!.Select(diaChi => new PhanHoiDiaChiGiao
            {
                MaDiaChi = diaChi.MaDiaChi,
                NguoiNhan = diaChi.NguoiNhan,
                SoDienThoaiNhan = diaChi.SoDienThoaiNhan,
                DiaChiDayDu = diaChi.DiaChiDayDu,
                LaMacDinh = diaChi.LaMacDinh
            }).ToList()
        };
    }
}
