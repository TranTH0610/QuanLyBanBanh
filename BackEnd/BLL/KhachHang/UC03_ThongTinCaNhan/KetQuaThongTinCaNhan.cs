using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.BLL.KhachHang.UC03_ThongTinCaNhan;

/// <summary>Kết quả nội bộ để controller phân biệt thành công, hồ sơ thiếu và hồ sơ bị khóa.</summary>
public sealed record KetQuaThongTinCaNhan(
    TrangThaiThongTinCaNhan TrangThai,
    HoSoKhachHang? HoSo = null,
    List<DiaChiGiao>? CacDiaChi = null);

/// <summary>Các kết quả nghiệp vụ UC-03, không kèm thông tin bí mật.</summary>
public enum TrangThaiThongTinCaNhan
{
    ThanhCong,
    KhongTimThay,
    KhongDuocPhep
}
