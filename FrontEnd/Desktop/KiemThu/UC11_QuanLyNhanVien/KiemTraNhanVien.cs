using System.Text.Json;
using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.ApiClients.Admin.UC11_QuanLyNhanVien;

namespace LoViSong.Desktop.KiemThu.UC11_QuanLyNhanVien;

/// <summary>Kiểm tra riêng màn hình nhân viên bằng API thật và tài khoản tạm.</summary>
internal static class KiemTraNhanVien
{
    /// <summary>Chạy native Forms trên luồng STA; cửa sổ thử nằm ngoài màn hình.</summary>
    public static void Chay()
    {
        using Form chu = new()
        {
            ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
            Location = new Point(-2400, -1400), Size = new Size(1200, 850)
        };
        chu.Shown += async (_, _) =>
        {
            try { await KiemTraAsync(chu); }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT WinForms UC-11: " + loi.Message);
                Environment.ExitCode = 1;
            }
            finally { chu.Close(); }
        };
        Application.Run(chu);
    }

    /// <summary>Kiểm tra form bắt buộc, tạo, tra cứu, sửa vai trò, khóa/mở và trạng thái trống.</summary>
    private static async Task KiemTraAsync(Form chu)
    {
        var phien = JsonSerializer.Deserialize<PhanHoiDangNhap>(Environment.GetEnvironmentVariable("LOVISONG_PHIEN_ADMIN")!)!;
        string tenThu = Environment.GetEnvironmentVariable("LOVISONG_TEN_THU")!;
        using KhachQuanLyNhanVien khach = new(phien);
        using FrmNhanVien tao = new(khach, null);
        HienNgoaiManHinh(tao, chu);
        var luu = Tim<Button>(tao, "LuuNhanVien");
        luu.PerformClick();
        BaoDam(Tim<Label>(tao, "ThongBaoNhanVien").Text.StartsWith("Nhập đủ"), "Phải kiểm tra trường bắt buộc.");
        Tim<TextBox>(tao, "HoTen").Text = "Nhân viên Windows Forms";
        Tim<TextBox>(tao, "SoDienThoai").Text = "05" + Random.Shared.NextInt64(10000000, 99999999);
        Tim<TextBox>(tao, "TenDangNhap").Text = tenThu;
        Tim<TextBox>(tao, "MatKhau").Text = Environment.GetEnvironmentVariable("LOVISONG_MAT_KHAU_THU")!;
        BaoDam(Tim<TextBox>(tao, "MatKhau").UseSystemPasswordChar, "Mật khẩu phải được che.");
        LuuAnh(tao, "WinForms-ThemNhanVien.png");
        luu.PerformClick();
        luu.PerformClick();
        await ChoAsync(() => !tao.Visible);
        BaoDam(tao.DialogResult == DialogResult.OK, "Tạo nhân viên phải thành công qua API.");
        var danhSach = await khach.LayDanhSachAsync(tenThu, CancellationToken.None);
        BaoDam(danhSach.Count == 1, "Bấm hai lần không được tạo trùng.");
        var nhanVien = danhSach.Single();

        using UcNhanVien trang = new(phien) { Dock = DockStyle.Fill };
        chu.Controls.Add(trang);
        await ChoAsync(() => Tim<DataGridView>(trang, "DanhSachNhanVien").Rows.Count > 0);
        Tim<TextBox>(trang, "TuKhoaNhanVien").Text = tenThu;
        await trang.TaiAsync();
        BaoDam(Tim<DataGridView>(trang, "DanhSachNhanVien").Rows.Count == 1, "Tra cứu trên màn hình phải đọc dữ liệu thật.");

        using FrmNhanVien sua = new(khach, nhanVien);
        HienNgoaiManHinh(sua, chu);
        BaoDam(Tim<TextBox>(sua, "TenDangNhap").ReadOnly && sua.Controls.Find("MatKhau", true).Length == 0,
            "Sửa hồ sơ phải giữ tên đăng nhập, không có ô đặt lại mật khẩu.");
        Tim<TextBox>(sua, "HoTen").Text = "Nhân viên sau cập nhật";
        Tim<ComboBox>(sua, "LoaiNhanVien").SelectedIndex = 1;
        Tim<Button>(sua, "LuuNhanVien").PerformClick();
        await ChoAsync(() => !sua.Visible);
        var daSua = await khach.XemChiTietAsync(nhanVien.MaNhanVien, CancellationToken.None);
        BaoDam(daSua.HoTen == "Nhân viên sau cập nhật" && daSua.VaiTro == "GIAO_HANG", "Sửa native phải đồng bộ vai trò.");

        await khach.CapNhatAsync(daSua.MaNhanVien, new YeuCauCapNhatNhanVien
        {
            HoTen = daSua.HoTen, SoDienThoai = daSua.SoDienThoai,
            LoaiNhanVien = daSua.LoaiNhanVien, TrangThaiTaiKhoan = "LOCKED"
        }, CancellationToken.None);
        await trang.TaiAsync();
        BaoDam(Tim<DataGridView>(trang, "DanhSachNhanVien").Rows[0].Cells[4].Value?.ToString() == "Đã khóa", "Bảng phải hiện trạng thái khóa thật.");
        LuuAnh(chu, "WinForms-NhanVien.png");
        await khach.CapNhatAsync(daSua.MaNhanVien, new YeuCauCapNhatNhanVien
        {
            HoTen = daSua.HoTen, SoDienThoai = daSua.SoDienThoai,
            LoaiNhanVien = daSua.LoaiNhanVien, TrangThaiTaiKhoan = "ACTIVE"
        }, CancellationToken.None);
        BaoDam((await khach.XemChiTietAsync(daSua.MaNhanVien, CancellationToken.None)).TrangThaiNhanVien == "ACTIVE", "Mở lại phải đồng bộ hồ sơ.");
        Tim<TextBox>(trang, "TuKhoaNhanVien").Text = tenThu + "khong_co";
        await trang.TaiAsync();
        BaoDam(Tim<Label>(trang, "ThongBaoDanhSachNhanVien").Text == "Không có nhân viên phù hợp.", "Tra cứu trống cần thông báo rõ.");
        Console.WriteLine("ĐẠT: 8 trường hợp Windows Forms UC-11 với API thật.");
    }

    /// <summary>Tìm control theo tên để thao tác như màn hình thật.</summary>
    private static T Tim<T>(Control goc, string ten) where T : Control
    {
        return (T)goc.Controls.Find(ten, true).Single();
    }

    /// <summary>Hiện cửa sổ thử nhưng không chiếm vị trí làm việc của người dùng.</summary>
    private static void HienNgoaiManHinh(Form hop, Form chu)
    {
        hop.StartPosition = FormStartPosition.Manual;
        hop.Location = new Point(-2400, -1400);
        hop.Show(chu);
    }

    /// <summary>Lưu ảnh để kiểm tra bố cục đúng màn hình UC-11.</summary>
    private static void LuuAnh(Form cuaSo, string tenTep)
    {
        string thuMuc = "BackEnd/KiemThu/UC11_QuanLyNhanVien/obj/DoiChieu";
        Directory.CreateDirectory(thuMuc);
        using Bitmap anh = new(cuaSo.Width, cuaSo.Height);
        cuaSo.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
        anh.Save(Path.Combine(thuMuc, tenTep));
    }

    /// <summary>Chờ bất đồng bộ, giữ message loop hoạt động.</summary>
    private static async Task ChoAsync(Func<bool> dieuKien)
    {
        for (int lan = 0; lan < 100; lan++)
        {
            if (dieuKien()) return;
            await Task.Delay(100);
        }
        throw new InvalidOperationException("Hết thời gian chờ màn hình nhân viên.");
    }

    /// <summary>Dừng đúng trường hợp có sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
