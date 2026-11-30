using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;
using LoViSong.Desktop.ApiClients.Admin.UC14_QuanLyKhachHang;

namespace LoViSong.Desktop.KiemThu.UC14_QuanLyKhachHang;

/// <summary>Chỉ kiểm tra màn hình UC-14 bằng API thật, cửa sổ thử ngoài vùng làm việc.</summary>
internal static class KiemTraKhachHang
{
    /// <summary>Mở message loop STA để kiểm tra yêu cầu bất đồng bộ của WinForms.</summary>
    public static void Chay()
    {
        using Form chu = new()
        {
            ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
            Location = new Point(-2400, -1400), Size = new Size(1350, 850)
        };
        chu.Shown += async (_, _) =>
        {
            try { await KiemTraAsync(chu); }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT WinForms UC-14: " + loi.Message);
                Environment.ExitCode = 1;
            }
            finally { chu.Close(); }
        };
        Application.Run(chu);
    }

    /// <summary>Kiểm tra danh sách, hồ sơ, lý do, khóa/mở thật, xung đột và trạng thái trống.</summary>
    private static async Task KiemTraAsync(Form chu)
    {
        var phien = JsonSerializer.Deserialize<PhanHoiDangNhap>(Environment.GetEnvironmentVariable("LOVISONG_PHIEN_ADMIN")!)!;
        int maKhach = int.Parse(Environment.GetEnvironmentVariable("LOVISONG_MA_KHACH")!);
        using var trang = new UcKhachHang(phien) { Dock = DockStyle.Fill };
        chu.Controls.Add(trang);
        await ChoAsync(() => Tim<Button>(trang, "TimKhachHang").Enabled);
        Tim<TextBox>(trang, "CustomerSearch").Text = "KH" + maKhach;
        await trang.TaiAsync();
        var bang = Tim<DataGridView>(trang, "CustomerGrid");
        BaoDam(bang.Rows.Count == 1 && bang.ReadOnly && Convert.ToInt32(bang.Rows[0].Cells[2].Value) == 1,
            "Phải tra đúng một khách và một đơn thật.");
        var nutTim = Tim<Button>(trang, "TimKhachHang");
        BaoDam(nutTim.Bottom <= nutTim.Parent!.ClientSize.Height, "Nút tìm không được cắt chiều cao.");
        using var api = new KhachQuanLyKhachHang(phien);
        var hoSo = await api.XemHoSoAsync(maKhach, CancellationToken.None);
        using (var xem = new FrmHoSoKhachHang(hoSo))
        {
            BaoDam(Tim<DataGridView>(xem, "LichSuDonKhachHang").Rows.Count == 1, "Hộp hồ sơ phải hiển thị lịch sử thật.");
        }
        using (var khoa = new FrmKhoaMoKhachHang(api, hoSo.KhachHang))
        {
            await khoa.LuuAsync();
            BaoDam(Tim<Label>(khoa, "ThongBaoKhoaMoKhachHang").Text.Contains("nhập lý do"), "Không khóa khi thiếu lý do.");
            Tim<TextBox>(khoa, "LyDoKhoaKhachHang").Text = "Kiểm tra khóa WinForms";
            await khoa.LuuAsync();
            BaoDam(khoa.DialogResult == DialogResult.OK, "Phải lưu khóa thành công.");
        }
        var daKhoa = await api.XemHoSoAsync(maKhach, CancellationToken.None);
        BaoDam(daKhoa.KhachHang.TrangThaiTaiKhoan == "LOCKED" && daKhoa.KhachHang.TrangThaiHoSo == "BLOCKED", "Khóa phải đồng bộ database.");
        // Snapshot trước khi khóa đã cũ: hộp thoại không được tự gửi lại sau 409.
        using (var cu = new FrmKhoaMoKhachHang(api, hoSo.KhachHang))
        {
            Tim<TextBox>(cu, "LyDoKhoaKhachHang").Text = "Trạng thái cũ";
            await cu.LuuAsync();
            BaoDam(!Tim<Button>(cu, "XacNhanKhoaMoKhachHang").Enabled
                && Tim<Label>(cu, "ThongBaoKhoaMoKhachHang").Text.Contains("tải lại"), "Xung đột phải yêu cầu tải lại và dừng ghi đè.");
        }
        using (var mo = new FrmKhoaMoKhachHang(api, daKhoa.KhachHang))
        {
            await mo.LuuAsync();
            BaoDam(mo.DialogResult == DialogResult.OK, "Mở tài khoản không bắt buộc lý do.");
        }
        await trang.TaiAsync();
        BaoDam(bang.Rows[0].Cells[3].Value?.ToString() == "Hoạt động", "Danh sách phải tải trạng thái mới.");
        string thuMuc = "BackEnd/KiemThu/UC14_QuanLyKhachHang/obj/DoiChieu";
        Directory.CreateDirectory(thuMuc);
        using (Bitmap anh = new(chu.Width, chu.Height))
        {
            chu.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
            anh.Save(Path.Combine(thuMuc, "WinForms-KhachHang.png"));
        }
        Tim<TextBox>(trang, "CustomerSearch").Text = "khong-khop-" + maKhach;
        await trang.TaiAsync();
        BaoDam(bang.Rows.Count == 0 && Tim<Label>(trang, "ThongBaoKhachHang").Text.Contains("Không tìm thấy"), "Trống không được giữ dữ liệu cũ.");
        using var chuaDangNhap = new UcKhachHang();
        await chuaDangNhap.TaiAsync();
        BaoDam(Tim<Label>(chuaDangNhap, "ThongBaoKhachHang").Text.Contains("đăng nhập lại"), "Không có phiên không được hiện khách mẫu.");
        Console.WriteLine("ĐẠT: WinForms UC-14 — tìm/hồ sơ, lý do, khóa/mở thật, xung đột, trống và phiên Admin.");
    }

    /// <summary>Tìm control thật theo tên của màn hình.</summary>
    private static T Tim<T>(Control goc, string ten) where T : Control
    {
        return (T)goc.Controls.Find(ten, true).Single();
    }

    /// <summary>Chờ tải ban đầu với giới hạn, không chặn message loop.</summary>
    private static async Task ChoAsync(Func<bool> dieuKien)
    {
        for (int lan = 0; lan < 100; lan++)
        {
            if (dieuKien()) return;
            await Task.Delay(100);
        }
        throw new InvalidOperationException("Hết thời gian chờ giao diện khách hàng.");
    }

    /// <summary>Dừng tại đúng điều kiện có sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
