using System.Data;
using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.BLL.KhachHang.UC04_XemBanh;
using LoViSong.BLL.KhachHang.UC05_TimKiemBanh;
using LoViSong.Domain;
using LoViSong.KiemThu.DungChung;
using LoViSong.KiemThu.UC04_XemBanh;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace LoViSong.KiemThu.UC05_TimKiemBanh;

/// <summary>Kiểm tra UC-05 bằng dữ liệu tạm; chỉ kiểm tra thêm hai điểm dùng chung của UC-04.</summary>
internal static class KiemThuTimKiemBanh
{
    private static int soYeuCauDat;

    /// <summary>Mở API riêng, dùng lại bộ bánh thử và dọn đúng tiền tố ngẫu nhiên của lần chạy.</summary>
    public static async Task<int> Main(string[] thamSo)
    {
        using MayChuApiKiemThu mayChu = new();
        string ketNoi = mayChu.CauHinh.GetConnectionString("QuanLyBanBanh")!;
        DuLieuKiemThuBanh duLieu = new(ketNoi);
        try
        {
            await mayChu.KhoiDongAsync();
            duLieu.TaoDuLieu();
            int maDanhMucTrong = TaoDanhMucTrong(ketNoi, duLieu.TienTo);
            if (thamSo.Contains("--web"))
            {
                await KiemTraWebAsync(mayChu.DiaChiApi, duLieu, maDanhMucTrong);
            }
            else
            {
                await KiemTraApiAsync(mayChu.KhachHttp, duLieu, maDanhMucTrong);
                KiemTraDauVaoDomain(ketNoi);
                KiemTraThuTuTruyVan(ketNoi, duLieu);
                Console.WriteLine($"ĐẠT: {soYeuCauDat} yêu cầu API, 2 điều kiện Domain và 4 luồng thứ tự UC-05.");
            }

            BaoDam(duLieu.TonKhongThayDoi(), "Tìm/lọc không được thay đổi tồn.");
            return 0;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT: " +
                (loi is InvalidOperationException ? loi.Message : loi.GetType().Name));
            return 1;
        }
        finally
        {
            duLieu.DonDuLieu();
        }
    }

    /// <summary>Tạo một danh mục hoạt động chưa có bánh, cùng tiền tố để bộ dữ liệu dùng chung tự dọn.</summary>
    private static int TaoDanhMucTrong(string chuoiKetNoi, string tienTo)
    {
        using SqlConnection ketNoi = new(chuoiKetNoi);
        ketNoi.Open();
        using SqlCommand lenh = new("""
            INSERT INTO dbo.DANH_MUC_BANH (ten_danh_muc, mo_ta, trang_thai)
            OUTPUT INSERTED.danh_muc_id VALUES (@ten, NULL, N'ACTIVE');
            """, ketNoi);
        lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 100).Value = tienTo + " Danh mục trống";
        return (int)lenh.ExecuteScalar()!;
    }

    /// <summary>Kiểm tra mặc định, tìm tên, kết hợp danh mục, ký tự nguyên văn và lỗi đầu vào.</summary>
    private static async Task KiemTraApiAsync(HttpClient khach, DuLieuKiemThuBanh duLieu, int maTrong)
    {
        const string timKiem = "/api/banh/tim-kiem";
        PhanHoiDanhSachBanh macDinh = (await DocAsync(khach, "/api/banh"))!;
        int maDanhMuc = macDinh.CacDanhMuc.Single(muc => muc.TenDanhMuc == duLieu.TenDanhMuc).MaDanhMuc;
        PhanHoiDanhSachBanh khongLoc = (await DocAsync(khach, timKiem))!;
        BaoDam(macDinh.CacBanh.Select(banh => banh.MaBanh).SequenceEqual(
            khongLoc.CacBanh.Select(banh => banh.MaBanh)), "Bỏ bộ lọc phải khớp danh sách UC-04.");

        PhanHoiDanhSachBanh tuKhoaTrang = (await DocAsync(khach, timKiem + "?tuKhoa=%20%20"))!;
        BaoDam(tuKhoaTrang.CacBanh.Count == macDinh.CacBanh.Count, "Từ khóa trắng phải trả mặc định.");
        PhanHoiDanhSachBanh theoTen = (await DocAsync(khach,
            timKiem + "?tuKhoa=" + Uri.EscapeDataString("  " + duLieu.TienTo.ToUpperInvariant() + " bÁnH  ")))!;
        BaoDam(theoTen.CacBanh.Count == 1 && theoTen.CacBanh[0].MaBanh == duLieu.CacMaBanh["conHang"],
            "Tìm tên Unicode phải trim và không phân biệt hoa thường; nhận " + theoTen.CacBanh.Count + " bánh.");
        BaoDam(theoTen.CacBanh[0].SoLuongKhaDung == 5 && theoTen.CacBanh[0].DonGiaHienHanh == 395123.45m,
            "Kết quả dùng lại giá và khả dụng của UC-04.");

        PhanHoiDanhSachBanh theoMuc = (await DocAsync(khach, timKiem + "?maDanhMuc=" + maDanhMuc))!;
        BaoDam(theoMuc.CacBanh.Count == 6 && theoMuc.CacBanh.All(banh => banh.MaDanhMuc == maDanhMuc),
            "Danh mục chỉ gồm bánh công khai; giữ cả bánh hết hàng.");
        BaoDam(theoMuc.CacBanh.Any(banh => banh.MaBanh == duLieu.CacMaBanh["hetTrangThai"] && !banh.CoTheDat),
            "Bánh hết hàng vẫn hiển thị nhưng không cho thêm giỏ.");
        PhanHoiDanhSachBanh ketHop = (await DocAsync(khach, timKiem + "?maDanhMuc=" + maDanhMuc
            + "&tuKhoa=" + Uri.EscapeDataString(duLieu.TienTo + " Bánh")))!;
        BaoDam(ketHop.CacBanh.Count == 1, "Hai điều kiện phải kết hợp bằng AND.");

        foreach (string truyVan in new[]
        {
            "?tuKhoa=" + Uri.EscapeDataString(duLieu.TienTo + " không có"),
            "?maDanhMuc=" + maTrong,
            "?maDanhMuc=2147483647",
            "?maDanhMuc=" + maTrong + "&tuKhoa=" + Uri.EscapeDataString(duLieu.TienTo),
            "?tuKhoa=%25", "?tuKhoa=%5B", "?tuKhoa=" + Uri.EscapeDataString("' OR 1=1 --")
        })
        {
            PhanHoiDanhSachBanh rong = (await DocAsync(khach, timKiem + truyVan))!;
            BaoDam(rong.CacBanh.Count == 0 && rong.CacDanhMuc.Any(muc => muc.MaDanhMuc == maTrong),
                "Kết quả rỗng phải còn danh mục để đổi/bỏ lọc; ký tự đặc biệt không phải wildcard/SQL.");
        }

        foreach (string truyVan in new[]
        {
            "?maDanhMuc=0", "?maDanhMuc=-1", "?maDanhMuc=abc", "?maDanhMuc=2147483648",
            "?tuKhoa=" + new string('a', 151)
        })
        {
            await DocAsync(khach, timKiem + truyVan, 400);
        }

        PhanHoiDanhSachBanh tienTo = (await DocAsync(khach, timKiem + "?tuKhoa=" + duLieu.TienTo))!;
        BaoDam(tienTo.CacBanh.Count == 6, "Từ khóa có dấu gạch dưới phải được tìm nguyên văn.");
        duLieu.DoiTrangThaiBanh("conHang", "TAM_NGUNG");
        PhanHoiDanhSachBanh daNgung = (await DocAsync(khach, timKiem + "?tuKhoa=" + duLieu.TienTo))!;
        BaoDam(daNgung.CacBanh.Count == 5, "Tìm lại phải đọc trạng thái mới, không dùng cache cũ.");

        using HttpResponseMessage chiTiet = await khach.GetAsync("/api/banh/" + duLieu.CacMaBanh["hetTrangThai"]);
        BaoDam(chiTiet.IsSuccessStatusCode, "Điểm dùng chung UC-04 phải vẫn xem được chi tiết hết hàng.");
        soYeuCauDat++;
    }

    /// <summary>Gọi công khai không JWT và xác nhận cache cùng mã phản hồi.</summary>
    private static async Task<PhanHoiDanhSachBanh?> DocAsync(HttpClient khach, string duongDan, int mongDoi = 200)
    {
        using HttpResponseMessage phanHoi = await khach.GetAsync(duongDan);
        BaoDam((int)phanHoi.StatusCode == mongDoi, $"Mong HTTP {mongDoi}, nhận {(int)phanHoi.StatusCode}.");
        soYeuCauDat++;
        if (mongDoi != 200)
        {
            return null;
        }

        BaoDam(phanHoi.Headers.CacheControl?.NoStore == true, "Không cache kết quả và tồn.");
        return await phanHoi.Content.ReadFromJsonAsync<PhanHoiDanhSachBanh>();
    }

    /// <summary>Xác nhận Domain cũng chặn mã và từ khóa sai khi được gọi trực tiếp, ngoài API.</summary>
    private static void KiemTraDauVaoDomain(string ketNoi)
    {
        Banh banh = new(new KhoBanh(new SqlConnectionFactory(ketNoi)));
        foreach (Action thaoTac in new Action[]
        {
            () => banh.TimTheoTen(new string('a', 151)),
            () => banh.LocTheoDanhMuc(0)
        })
        {
            bool daChan = false;
            try
            {
                thaoTac();
            }
            catch (ArgumentException)
            {
                daChan = true;
            }

            BaoDam(daChan, "Domain phải chặn đầu vào không hợp lệ trước khi truy vấn.");
        }
    }

    /// <summary>Chạy riêng Web UC-05 với cùng API/bánh tạm, không tạo dữ liệu thường trực.</summary>
    private static async Task KiemTraWebAsync(Uri api, DuLieuKiemThuBanh duLieu, int maTrong)
    {
        ProcessStartInfo thongTin = new("node")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        thongTin.ArgumentList.Add("FrontEnd/Web/KiemThu/UC05_TimKiemBanh/KiemTraTimKiemBanh.cjs");
        thongTin.Environment["LOVISONG_API_URL"] = api.ToString();
        thongTin.Environment["LOVISONG_KIEM_THU_CAC_BANH"] = JsonSerializer.Serialize(duLieu.CacMaBanh);
        thongTin.Environment["LOVISONG_KIEM_THU_TIEN_TO"] = duLieu.TienTo;
        thongTin.Environment["LOVISONG_KIEM_THU_TEN_DANH_MUC"] = duLieu.TenDanhMuc;
        thongTin.Environment["LOVISONG_KIEM_THU_DANH_MUC_TRONG"] = maTrong.ToString();
        using Process web = Process.Start(thongTin)!;
        Task<string> ketQua = web.StandardOutput.ReadToEndAsync();
        Task<string> loi = web.StandardError.ReadToEndAsync();
        await web.WaitForExitAsync();
        Console.Write(await ketQua);
        Console.Error.Write(await loi);
        BaoDam(web.ExitCode == 0, "Kiểm tra Web UC-05 không đạt.");
    }

    /// <summary>Kiểm tra query tìm tên trước danh mục, lọc danh mục sau kiểm tra và dừng sớm nếu danh mục không tồn tại.</summary>
    private static void KiemTraThuTuTruyVan(string ketNoi, DuLieuKiemThuBanh duLieu)
    {
        SqlConnectionFactory boKetNoi = new(ketNoi);
        KhoTimKiemTheoDoi kho = new(boKetNoi);
        Banh banh = new(kho);
        DanhMucBanh danhMuc = new(kho);
        DichVuXemBanh xemBanh = new(banh, danhMuc, kho, new KhoTonBanh(boKetNoi));
        DichVuTimKiemBanh dichVu = new(banh, xemBanh, danhMuc);
        int maDanhMuc = kho.LayDangHoatDong().Single(muc => muc.TenDanhMuc == duLieu.TenDanhMuc).MaDanhMuc;

        dichVu.TimKiem(duLieu.TienTo, null);
        BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "DocBanhTheoTen", "DocDanhMucTheoMa" }),
            "UC-05.1 phải tra tên trước rồi mới tra danh mục.");
        kho.CacLoiGoi.Clear();
        dichVu.TimKiem(string.Empty, maDanhMuc);
        BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "DocDanhMucTheoMa", "DocBanhTheoDanhMuc" }),
            "UC-05.2 phải xác nhận danh mục trước khi lọc bánh.");
        kho.CacLoiGoi.Clear();
        dichVu.TimKiem(duLieu.TienTo, maDanhMuc);
        BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "DocDanhMucTheoMa", "DocBanhTheoDanhMuc", "DocBanhTheoTen" }),
            "Kết hợp bộ lọc phải giữ hai lời gọi nghiệp vụ công khai của sơ đồ.");
        kho.CacLoiGoi.Clear();
        dichVu.TimKiem(string.Empty, int.MaxValue);
        BaoDam(kho.CacLoiGoi.SequenceEqual(new[] { "DocDanhMucTheoMa" }),
            "Danh mục không tồn tại không được tiếp tục gọi lọc bánh.");
    }

    /// <summary>Dừng bằng thông báo không chứa chuỗi kết nối hoặc bí mật.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
