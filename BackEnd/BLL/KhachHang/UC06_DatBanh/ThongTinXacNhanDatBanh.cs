using System.Security.Cryptography;
using System.Text.Json;
using LoViSong.Contracts.Responses.KhachHang.UC06_DatBanh;

namespace LoViSong.BLL.KhachHang.UC06_DatBanh;

/// <summary>Dữ liệu kỹ thuật có chữ ký của lần xem trước; không phải thuộc tính Domain hoặc bảng mới.</summary>
public sealed class ThongTinXacNhanDatBanh
{
    public int MaTaiKhoan { get; set; }
    public string MaDon { get; set; } = string.Empty;
    public string DauVetGio { get; set; } = string.Empty;
    public decimal PhiGiaoHang { get; set; }
    public DateTimeOffset HetHanLuc { get; set; }

    /// <summary>Chụp tên, giá và lượng theo thứ tự mã; ảnh và số khả dụng biến động không thuộc giá khách xác nhận.</summary>
    public static string TinhDauVet(List<PhanHoiMucDatBanh> cacMuc, decimal phiGiaoHang)
    {
        byte[] duLieu = JsonSerializer.SerializeToUtf8Bytes(new
        {
            PhiGiaoHang = phiGiaoHang,
            CacMuc = cacMuc.OrderBy(muc => muc.MaBanh).Select(muc => new
            {
                muc.MaBanh, muc.TenBanh, muc.DonGia, muc.SoLuong
            })
        });
        return Convert.ToHexString(SHA256.HashData(duLieu));
    }
}
