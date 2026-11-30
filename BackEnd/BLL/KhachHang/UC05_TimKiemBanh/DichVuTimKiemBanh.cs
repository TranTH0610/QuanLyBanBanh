using LoViSong.BLL.KhachHang.UC04_XemBanh;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.Domain;

namespace LoViSong.BLL.KhachHang.UC05_TimKiemBanh;

/// <summary>Phối hợp tìm/lọc của Banh và dùng lại dữ liệu hiển thị của UC-04.</summary>
public sealed class DichVuTimKiemBanh
{
    private readonly Banh lopBanh;
    private readonly DichVuXemBanh dichVuXemBanh;
    private readonly DanhMucBanh lopDanhMuc;

    /// <summary>Nhận lớp bánh dùng chung, không tạo bản sao Banh trong UC-05.</summary>
    public DichVuTimKiemBanh(Banh banh, DichVuXemBanh xemBanh, DanhMucBanh danhMuc)
    {
        lopBanh = banh;
        dichVuXemBanh = xemBanh;
        lopDanhMuc = danhMuc;
    }

    /// <summary>UC-05.1 tra tên trước danh mục; UC-05.2 kiểm tra danh mục trước khi lọc bánh.</summary>
    public PhanHoiDanhSachBanh TimKiem(string tuKhoa, int? maDanhMuc)
    {
        Dictionary<int, DanhMucBanh> danhMucDaKiemTra = new();
        List<Banh> cacBanh;
        if (maDanhMuc.HasValue)
        {
            if (maDanhMuc.Value <= 0)
            {
                throw new ArgumentException("Mã danh mục phải là số nguyên dương.");
            }

            DanhMucBanh? danhMuc = lopDanhMuc.TimTheoMa(maDanhMuc.Value);
            if (danhMuc is null || danhMuc.TrangThai != "ACTIVE")
            {
                return dichVuXemBanh.TaoDanhSach(new List<Banh>(), danhMucDaKiemTra);
            }

            danhMucDaKiemTra.Add(danhMuc.MaDanhMuc, danhMuc);
            cacBanh = lopBanh.LocTheoDanhMuc(maDanhMuc.Value);
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                // Hai sơ đồ riêng được kết hợp: lọc danh mục hợp lệ rồi giao với kết quả tìm tên.
                HashSet<int> cacMaPhuHopTen = lopBanh.TimTheoTen(tuKhoa)
                    .Select(banh => banh.MaBanh).ToHashSet();
                cacBanh.RemoveAll(banh => !cacMaPhuHopTen.Contains(banh.MaBanh));
            }
        }
        else
        {
            cacBanh = lopBanh.TimTheoTen(tuKhoa);
            foreach (int ma in cacBanh.Select(banh => banh.MaDanhMuc).Distinct())
            {
                DanhMucBanh? danhMuc = lopDanhMuc.TimTheoMa(ma);
                if (danhMuc is not null && danhMuc.TrangThai == "ACTIVE")
                {
                    danhMucDaKiemTra.Add(ma, danhMuc);
                }
            }
        }

        return dichVuXemBanh.TaoDanhSach(cacBanh, danhMucDaKiemTra);
    }
}
