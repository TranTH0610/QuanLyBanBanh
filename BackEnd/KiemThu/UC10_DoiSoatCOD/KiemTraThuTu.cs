using LoViSong.API.Configuration;
using LoViSong.BLL.Admin.UC10_DoiSoatCOD;
using LoViSong.BLL.DungChung.UC10_DoiSoatCOD;
using LoViSong.BLL.NhanVien.UC10_2_BanGiaoCOD;
using LoViSong.Contracts.Requests.Admin.UC10_DoiSoatCOD;
using LoViSong.Contracts.Requests.DungChung.UC10_DoiSoatCOD;
using LoViSong.Contracts.Requests.NhanVien.UC10_2_BanGiaoCOD;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC09_KetQuaGiaoHang;
using Microsoft.Extensions.DependencyInjection;

namespace LoViSong.KiemThu.UC10_DoiSoatCOD;

/// <summary>Đối chiếu thông điệp sequence và rollback sau ghi nhật ký bằng SQL thật.</summary>
internal static class KiemTraThuTu
{
    /// <summary>Chỉ dựng các dịch vụ liên quan UC-10, dùng cùng database của fixture.</summary>
    public static async Task KiemTraAsync(MayChuApiKiemThu mayChu, DuLieuGiaoHang duLieu, PhanHoiDangNhap nv, PhanHoiDangNhap ql)
    {
        int maPhieu = await KiemThuDoiSoat.TaoPhieuAsync(mayChu.KhachHttp, duLieu);
        ServiceCollection dichVu = new();
        dichVu.AddLogging();
        dichVu.AddDatabaseServices(mayChu.CauHinh);
        dichVu.ThemDichVuDangKy();
        dichVu.ThemDichVuKetQuaGiaoHang();
        dichVu.ThemDichVuDoiSoatCOD();
        dichVu.AddScoped<KhoDoiSoatTheoDoi>();
        dichVu.AddScoped<IKhoPhieuThuCOD>(p => p.GetRequiredService<KhoDoiSoatTheoDoi>());
        dichVu.AddScoped<IKhoDoiSoatCOD>(p => p.GetRequiredService<KhoDoiSoatTheoDoi>());
        dichVu.AddScoped<IKhoNhatKyQuanTri>(p => p.GetRequiredService<KhoDoiSoatTheoDoi>());
        using var nguon = dichVu.BuildServiceProvider();
        using var phamVi = nguon.CreateScope();
        var kho = phamVi.ServiceProvider.GetRequiredService<KhoDoiSoatTheoDoi>();
        var traCuu = phamVi.ServiceProvider.GetRequiredService<DichVuTraCuuCOD>();
        var khoan = traCuu.XemChiTiet(nv.MaTaiKhoan, "NHAN_VIEN", maPhieu);
        kho.CacLoiGoi.Clear();
        traCuu.TraCuu(nv.MaTaiKhoan, "NHAN_VIEN", new YeuCauTraCuuCOD());
        KiemThuDoiSoat.BaoDam(kho.CacLoiGoi[0] == "LayTheoKhoangNgay" && kho.CacLoiGoi.Skip(1).All(p => p == "TimDoiSoat"), "Sequence 3.37 sai bên gọi/thứ tự.");
        kho.CacLoiGoi.Clear();
        phamVi.ServiceProvider.GetRequiredService<DichVuBanGiaoCOD>().GhiNhan(nv.MaTaiKhoan, maPhieu, khoan.SoTienDaThu, true);
        KiemThuDoiSoat.BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimPhieu", "TimDoiSoat", "GhiNhanBanGiao" }), "Sequence 3.38 sai thứ tự.");
        var daNhan = traCuu.XemChiTiet(ql.MaTaiKhoan, "ADMIN", maPhieu);
        kho.CacLoiGoi.Clear();
        kho.LoiSauNhatKy = true;
        bool daLoi = false;
        try
        {
            phamVi.ServiceProvider.GetRequiredService<DichVuKiemTraCOD>().KiemTra(ql.MaTaiKhoan, maPhieu,
                new YeuCauKiemTraCOD { KetQua = "DANG_XU_LY", HuongXuLy = "Thử rollback", ThoiDiemDaDoc = daNhan.ThoiDiemCapNhat });
        }
        catch (InvalidOperationException) { daLoi = true; }
        KiemThuDoiSoat.BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "TimPhieu", "TimDoiSoat", "CapNhatKetQua", "GhiNhatKy" }), "Sequence 3.39 sai thứ tự.");
        var sauLoi = await KiemThuDoiSoat.Doc(mayChu.KhachHttp, maPhieu, ql);
        KiemThuDoiSoat.BaoDam(daLoi && sauLoi.ThoiDiemCapNhat == daNhan.ThoiDiemCapNhat
            && sauLoi.KetQuaDoiSoat == "DU_TIEN" && sauLoi.LichSu.Count == 0, "Lỗi sau INSERT nhật ký phải rollback cả đối soát và nhật ký.");
    }
}
