using LoViSong.Contracts.Requests.KhachHang.DungChung;

namespace LoViSong.Contracts.Requests.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Nhận liên hệ và địa chỉ đang chọn để lưu chung; chủ hồ sơ luôn lấy từ phiên.</summary>
public sealed class YeuCauCapNhatHoSo : ThongTinLienHeKhachHang
{
    public YeuCauCapNhatDiaChi? DiaChi { get; set; }
}
