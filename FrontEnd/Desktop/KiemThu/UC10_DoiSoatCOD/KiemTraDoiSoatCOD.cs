using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;
using LoViSong.Desktop.Admin.UC10_DoiSoatCOD;
using LoViSong.Desktop.ApiClients.Admin.UC10_DoiSoatCOD;

namespace LoViSong.Desktop.KiemThu.UC10_DoiSoatCOD;

/// <summary>Kiểm tra riêng native Windows Forms UC-10 bằng API thật và tài khoản tạm.</summary>
internal static class KiemTraDoiSoatCOD
{
    /// <summary>Chạy trong message loop STA; mọi cửa sổ thử nằm ngoài vùng hiển thị.</summary>
    public static void Chay()
    {
        using Form chu = new() { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2400, -1400), Size = new Size(1200, 800) };
        chu.Shown += async (_, _) =>
        {
            try { await KiemTraAsync(chu); }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT WinForms UC-10: " + loi.Message);
                Environment.ExitCode = 1;
            }
            finally { chu.Close(); }
        };
        Application.Run(chu);
    }

    /// <summary>Kiểm tra chưa bàn giao, bảng thật, điều kiện ghi chú, lưu và xung đột phiên bản.</summary>
    private static async Task KiemTraAsync(Form chu)
    {
        var phien = JsonSerializer.Deserialize<PhanHoiDangNhap>(Environment.GetEnvironmentVariable("LOVISONG_PHIEN_ADMIN")!)!;
        int maPhieu = int.Parse(Environment.GetEnvironmentVariable("LOVISONG_MA_PHIEU")!);
        using KhachDoiSoatCOD khach = new(phien);
        var chuaNhan = await khach.XemChiTietAsync(maPhieu, CancellationToken.None);
        using (FrmKiemTraCOD hopTrong = new(khach, chuaNhan))
        {
            BaoDam(!TatCa(hopTrong).OfType<Button>().Single(b => b.Text == "Lưu kiểm tra").Enabled, "Chưa bàn giao phải khóa lưu kiểm tra.");
        }

        using UcDoiSoat trang = new(phien) { Dock = DockStyle.Fill };
        chu.Controls.Add(trang);
        await ChoAsync(() => TatCa(trang).OfType<DataGridView>().Single().Rows.Cast<DataGridViewRow>()
            .Any(r => r.Tag is PhanHoiKhoanCOD p && p.MaPhieuThu == maPhieu));

        using HttpClient http = new() { BaseAddress = new Uri(Environment.GetEnvironmentVariable("LOVISONG_API_URL")!) };
        using var dangNhap = await http.PostAsJsonAsync("/api/dang-nhap", new
        {
            TenDangNhap = Environment.GetEnvironmentVariable("LOVISONG_TEN_NV"),
            MatKhau = Environment.GetEnvironmentVariable("LOVISONG_MAT_KHAU_THU")
        });
        dangNhap.EnsureSuccessStatusCode();
        var nhanVien = (await dangNhap.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", nhanVien.MaTruyCap);
        using var nhan = await http.PostAsJsonAsync("/api/nhan-vien/ban-giao-cod/" + maPhieu,
            new { SoTienBanGiao = chuaNhan.SoTienDaThu - 0.25m, DaNhanTien = true });
        nhan.EnsureSuccessStatusCode();
        var daNhan = await khach.XemChiTietAsync(maPhieu, CancellationToken.None);

        using FrmKiemTraCOD hop = new(khach, daNhan);
        hop.ShowInTaskbar = false;
        hop.StartPosition = FormStartPosition.Manual;
        hop.Location = new Point(-2400, -1400);
        hop.Show(chu);
        Directory.CreateDirectory("BackEnd/KiemThu/UC10_DoiSoatCOD/obj/DoiChieu");
        using (Bitmap anhHop = new(hop.Width, hop.Height))
        {
            hop.DrawToBitmap(anhHop, new Rectangle(Point.Empty, anhHop.Size));
            anhHop.Save("BackEnd/KiemThu/UC10_DoiSoatCOD/obj/DoiChieu/WinForms-KiemTraCOD.png");
        }
        var nutLuu = TatCa(hop).OfType<Button>().Single(b => b.Text == "Lưu kiểm tra");
        var ghiChu = TatCa(hop).OfType<TextBox>().Single(t => !t.ReadOnly);
        ghiChu.Text = "";
        nutLuu.PerformClick();
        BaoDam(TatCa(hop).OfType<Label>().Any(l => l.Text.StartsWith("Cần nhập hướng xử lý")), "Chênh lệch phải yêu cầu ghi chú.");
        BaoDam(TatCa(hop).OfType<NumericUpDown>().Count() == 0, "Số tiền không được có ô sửa.");
        ghiChu.Text = "Đã kiểm tra tại WinForms <b>giữ nguyên</b>";
        TatCa(hop).OfType<ComboBox>().Single().SelectedIndex = 1;
        nutLuu.PerformClick();
        await ChoAsync(() => !hop.Visible);
        BaoDam(hop.DialogResult == DialogResult.OK, "Lưu kết quả native phải thành công.");
        var sau = await khach.XemChiTietAsync(maPhieu, CancellationToken.None);
        BaoDam(sau.KetQuaDoiSoat == "DANG_XU_LY" && sau.LichSu.Count == 1 && sau.NguoiNhanBanGiao == daNhan.NguoiNhanBanGiao
            && sau.SoTienBanGiao == daNhan.SoTienBanGiao, "Lưu phải giữ tiền/người nhận và có nhật ký.");

        using FrmKiemTraCOD hopCu = new(khach, daNhan);
        hopCu.ShowInTaskbar = false;
        hopCu.StartPosition = FormStartPosition.Manual;
        hopCu.Location = new Point(-2400, -1400);
        hopCu.Show(chu);
        var luuCu = TatCa(hopCu).OfType<Button>().Single(b => b.Text == "Lưu kiểm tra");
        luuCu.PerformClick();
        await ChoAsync(() => TatCa(hopCu).OfType<Label>().Any(l => l.Text.Contains("Đóng hộp thoại")));
        BaoDam(!luuCu.Enabled, "Xung đột phiên bản phải khóa gửi lại.");
        hopCu.Close();

        await trang.TaiAsync();
        string thuMuc = Path.GetFullPath("BackEnd/KiemThu/UC10_DoiSoatCOD/obj/DoiChieu");
        Directory.CreateDirectory(thuMuc);
        using Bitmap anh = new(chu.Width, chu.Height);
        chu.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
        anh.Save(Path.Combine(thuMuc, "WinForms-DoiSoat.png"));
        using FrmKiemTraCOD hopLichSu = new(khach, sau);
        BaoDam(TatCa(hopLichSu).OfType<TextBox>().Any(t => t.ReadOnly && t.Text.Contains("Đã kiểm tra tại WinForms")), "Phải hiện lịch sử đã lưu.");
        Console.WriteLine("ĐẠT: 8 trường hợp Windows Forms UC-10 với API thật.");
    }

    /// <summary>Duyệt control con phục vụ kiểm tra native, không truy cập trường riêng.</summary>
    private static IEnumerable<Control> TatCa(Control goc)
    {
        foreach (Control con in goc.Controls)
        {
            yield return con;
            foreach (Control chau in TatCa(con)) yield return chau;
        }
    }

    /// <summary>Chờ trạng thái UI với giới hạn, không chặn message loop.</summary>
    private static async Task ChoAsync(Func<bool> dieuKien)
    {
        for (int lan = 0; lan < 100; lan++)
        {
            if (dieuKien()) return;
            await Task.Delay(100);
        }
        throw new InvalidOperationException("Hết thời gian chờ trạng thái Windows Forms UC-10.");
    }

    /// <summary>Dừng đúng trường hợp sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
