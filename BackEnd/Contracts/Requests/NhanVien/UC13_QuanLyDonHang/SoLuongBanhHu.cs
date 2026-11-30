using System.ComponentModel.DataAnnotations;

namespace LoViSong.Contracts.Requests.NhanVien.UC13_QuanLyDonHang;

/// <summary>Kết quả kiểm kê từng loại bánh trả về, không tạo thuộc tính mới trong Domain/schema.</summary>
public sealed class SoLuongBanhHu
{
    [Range(1, int.MaxValue)]
    public int MaBanh { get; set; }

    [Range(0, int.MaxValue)]
    public int SoLuongHu { get; set; }
}
