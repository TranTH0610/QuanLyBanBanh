using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;

namespace LoViSong.Desktop.Admin.UC15_QuanLyBanh;

/// <summary>Trang tồn sử dụng cùng cơ chế tải/lỗi/API của danh sách bánh.</summary>
internal sealed class UcTonBanh : UcQuanLyBanh
{
    /// <summary>Chọn chế độ tồn và truyền phiên Admin, không sao chép các hàm tải dữ liệu.</summary>
    public UcTonBanh(PhanHoiDangNhap? phien = null) : base(phien, true)
    {
    }
}
