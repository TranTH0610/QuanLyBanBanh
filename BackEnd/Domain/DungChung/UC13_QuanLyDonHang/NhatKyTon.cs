namespace LoViSong.Domain;

/// <summary>Bảy thuộc tính và phương thức ghi biến động theo lớp 4.3.9, dùng chung UC-13/UC-15.</summary>
public class NhatKyTon
{
    private readonly IKhoNhatKyTon khoNhatKy;
    public int MaNhatKyTon { get; set; }
    public int MaBanh { get; set; }
    public string LoaiBienDong { get; set; } = string.Empty;
    public int SoLuongThayDoi { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public int? MaNhanVienThucHien { get; set; }
    public DateTime ThoiDiemTao { get; set; }

    /// <summary>Nhận kho dùng chung với giao dịch xử lý tồn.</summary>
    public NhatKyTon(IKhoNhatKyTon kho)
    {
        khoNhatKy = kho;
    }

    /// <summary>Ghi loại biến động đúng schema, kèm lý do và người thực hiện.</summary>
    public void GhiBienDong(int maBanh, string loaiBienDong, int soLuongThayDoi, string lyDo, int? maNhanVienThucHien)
    {
        // UC-15.1 cho phép khởi tạo bằng 0; điều chỉnh thông thường vẫn phải khác 0.
        bool khoiTaoBangKhong = loaiBienDong == "NHAP_THEM" && lyDo == "Khởi tạo tồn ban đầu";
        if (maBanh <= 0 || soLuongThayDoi == 0 && !khoiTaoBangKhong || string.IsNullOrWhiteSpace(lyDo) || lyDo.Length > 255
            || maNhanVienThucHien <= 0 || loaiBienDong is not ("NHAP_THEM" or "DIEU_CHINH" or "HOAN_GIU" or "CHOT_BAN"))
        {
            throw new ArgumentException("Thông tin nhật ký tồn không hợp lệ.");
        }

        khoNhatKy.GhiBienDong(new NhatKyTon(khoNhatKy)
        {
            MaBanh = maBanh,
            LoaiBienDong = loaiBienDong,
            SoLuongThayDoi = soLuongThayDoi,
            LyDo = lyDo.Trim(),
            MaNhanVienThucHien = maNhanVienThucHien,
            ThoiDiemTao = DateTime.UtcNow
        });
    }
}
