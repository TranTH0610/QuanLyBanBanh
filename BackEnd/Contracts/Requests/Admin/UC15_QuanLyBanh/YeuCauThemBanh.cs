using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;

/// <summary>Chỉ thêm tồn ban đầu cho UC-15.1; sửa bánh không được sửa tồn qua form thông tin.</summary>
public sealed class YeuCauThemBanh : ThongTinBanh
{
    [Range(0, int.MaxValue)]
    public int SoLuongBanDau { get; set; }
}
