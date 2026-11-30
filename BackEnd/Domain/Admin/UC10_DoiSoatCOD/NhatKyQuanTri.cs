namespace LoViSong.Domain;

/// <summary>Bảy thuộc tính và GhiNhatKy theo mục 4.3.5; nullable theo schema chuẩn.</summary>
public class NhatKyQuanTri
{
    private readonly IKhoNhatKyQuanTri khoNhatKy;

    public long MaNhatKy { get; set; }
    public int MaTaiKhoanAdmin { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string DoiTuong { get; set; } = string.Empty;
    public int? MaDoiTuong { get; set; }
    public string? NoiDungThayDoi { get; set; }
    public DateTime ThoiDiemTao { get; set; }

    /// <summary>Nhận kho nhật ký dùng lại cho các UC quản trị sau này.</summary>
    public NhatKyQuanTri(IKhoNhatKyQuanTri khoLuuTru)
    {
        khoNhatKy = khoLuuTru;
    }

    /// <summary>Lưu dấu vết trước/sau của thao tác quản trị; thời điểm tạo do database sinh đúng schema.</summary>
    public void GhiNhatKy(int maTaiKhoanAdmin, string hanhDong, string doiTuong, int maDoiTuong, string noiDungThayDoi)
    {
        if (maTaiKhoanAdmin <= 0 || maDoiTuong <= 0 || string.IsNullOrWhiteSpace(hanhDong) || hanhDong.Length > 60
            || string.IsNullOrWhiteSpace(doiTuong) || doiTuong.Length > 50 || string.IsNullOrWhiteSpace(noiDungThayDoi))
        {
            throw new ArgumentException("Thông tin nhật ký quản trị không hợp lệ.");
        }

        khoNhatKy.GhiNhatKy(new NhatKyQuanTri(khoNhatKy)
        {
            MaTaiKhoanAdmin = maTaiKhoanAdmin,
            HanhDong = hanhDong,
            DoiTuong = doiTuong,
            MaDoiTuong = maDoiTuong,
            NoiDungThayDoi = noiDungThayDoi
        });
    }
}
