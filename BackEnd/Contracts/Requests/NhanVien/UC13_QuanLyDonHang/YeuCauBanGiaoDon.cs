using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;

/// <summary>Chọn người giao và xác nhận việc đóng gói/bàn giao thực tế.</summary>
public sealed class YeuCauBanGiaoDon
{
    [Range(1, int.MaxValue)]
    public int MaNguoiGiaoHang { get; set; }
    public bool DaBanGiaoThucTe { get; set; }
}
