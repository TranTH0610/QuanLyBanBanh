using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.Admin.UC15_QuanLyBanh;
using LoViSong.Desktop.ApiClients.Admin.UC15_QuanLyBanh;

namespace LoViSong.Desktop.KiemThu.UC15_QuanLyBanh;

/// <summary>Kiểm tra riêng các trang và form UC-15 bằng API thật.</summary>
internal static class KiemTraBanh
{
    /// <summary>Chạy message loop STA với cửa sổ thử ngoài vùng làm việc.</summary>
    public static void Chay()
    {
        using Form chu = new()
        {
            ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
            Location = new Point(-2400, -1400), Size = new Size(1300, 850)
        };
        chu.Shown += async (_, _) =>
        {
            try { await KiemTraAsync(chu); }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT WinForms UC-15: " + loi.Message);
                Environment.ExitCode = 1;
            }
            finally { chu.Close(); }
        };
        Application.Run(chu);
    }

    /// <summary>Kiểm tra danh sách, thêm/sửa/ngừng, tồn có lý do, số âm và trạng thái rỗng.</summary>
    private static async Task KiemTraAsync(Form chu)
    {
        var phien = JsonSerializer.Deserialize<PhanHoiDangNhap>(Environment.GetEnvironmentVariable("LOVISONG_PHIEN_ADMIN")!)!;
        string tienTo = Environment.GetEnvironmentVariable("LOVISONG_TIEN_TO")!;
        using var api = new KhachQuanLyBanh(phien);
        using var trang = new UcQuanLyBanh(phien) { Dock = DockStyle.Fill };
        chu.Controls.Add(trang);
        await ChoAsync(() => Tim<Button>(trang, "TimBanh").Enabled);
        Tim<TextBox>(trang, "TuKhoaBanh").Text = tienTo;
        await trang.TaiAsync();
        BaoDam(Tim<DataGridView>(trang, "DanhSachBanh").Rows.Count == 8, "Danh sách quản lý phải gồm cả bánh ngừng bán và thiếu tồn.");
        var danhSach = await api.TraCuuAsync(tienTo, null, CancellationToken.None);
        string tenMoi = tienTo + " Desktop";
        using (var them = new FrmBanh(api, null, danhSach.CacDanhMuc))
        {
            Tim<TextBox>(them, "TenBanh").Text = tenMoi;
            Tim<ComboBox>(them, "MaDanhMuc").SelectedValue = danhSach.CacBanh[0].MaDanhMuc;
            Tim<NumericUpDown>(them, "SoLuongBanDau").Value = 3;
            Tim<NumericUpDown>(them, "DonGia").Value = 17500.50m;
            ChupForm(them, "WinForms-ThemBanh.png");
            await them.LuuAsync();
            BaoDam(them.DialogResult == DialogResult.OK, "Form phải thêm bánh thành công.");
        }
        var moi = (await api.TraCuuAsync(tenMoi, null, CancellationToken.None)).CacBanh.Single();
        BaoDam(moi.SoLuongHienCo == 3 && moi.SoLuongDangGiu == 0, "Thêm bánh phải khởi tạo tồn thật.");
        using (var sua = new FrmBanh(api, moi, danhSach.CacDanhMuc))
        {
            Tim<NumericUpDown>(sua, "DonGia").Value = 20000;
            Tim<ComboBox>(sua, "TrangThaiBan").SelectedIndex = 1;
            ChupForm(sua, "WinForms-SuaBanh.png");
            await sua.LuuAsync();
            if (sua.DialogResult != DialogResult.OK)
            {
                throw new InvalidOperationException("Form sửa chưa lưu: " + Tim<Label>(sua, "ThongBaoBanh").Text);
            }
        }
        moi = (await api.TraCuuAsync("", moi.MaBanh, CancellationToken.None)).CacBanh.Single();
        BaoDam(moi.TrangThaiBan == "TAM_NGUNG" && moi.DonGiaHienHanh == 20000, "Phải đọc đúng thay đổi từ database.");
        using (var ton = new FrmBanh(api, moi, danhSach.CacDanhMuc, true))
        {
            Tim<NumericUpDown>(ton, "SoLuongThayDoi").Value = -4;
            await ton.LuuAsync();
            BaoDam(Tim<Label>(ton, "ThongBaoBanh").Text.Length > 0, "Thiếu lý do phải báo lỗi và giữ form.");
            Tim<TextBox>(ton, "LyDo").Text = "Kiểm kê bánh";
            await ton.LuuAsync();
            BaoDam(Tim<Label>(ton, "ThongBaoBanh").Text.Contains("lượng đang giữ"), "Không giảm tồn xuống âm.");
            Tim<NumericUpDown>(ton, "SoLuongThayDoi").Value = -1;
            ChupForm(ton, "WinForms-DieuChinhTon.png");
            await ton.LuuAsync();
            BaoDam(ton.DialogResult == DialogResult.OK, "Điều chỉnh hợp lệ phải lưu thành công.");
        }
        BaoDam((await api.TraCuuAsync("", moi.MaBanh, CancellationToken.None)).CacBanh.Single().SoLuongHienCo == 2,
            "Tồn thật phải giảm đúng một bánh.");
        Tim<TextBox>(trang, "TuKhoaBanh").Text = tenMoi;
        await trang.TaiAsync();
        Chup(trang.FindForm()!, "WinForms-QuanLyBanh.png");
        Tim<TextBox>(trang, "TuKhoaBanh").Text = "khong-khop-" + tienTo;
        await trang.TaiAsync();
        BaoDam(Tim<DataGridView>(trang, "DanhSachBanh").Rows.Count == 0, "Bảng trống không được giữ dữ liệu cũ.");
        chu.Controls.Remove(trang);
        using var trangTon = new UcTonBanh(phien) { Dock = DockStyle.Fill };
        chu.Controls.Add(trangTon);
        await ChoAsync(() => Tim<Button>(trangTon, "TimBanh").Enabled);
        Tim<TextBox>(trangTon, "TuKhoaBanh").Text = tenMoi;
        await trangTon.TaiAsync();
        BaoDam(Tim<DataGridView>(trangTon, "DanhSachBanh").Rows.Count == 1, "Trang tồn phải dùng chung API thật.");
        Chup(chu, "WinForms-TonBanh.png");
        Console.WriteLine("ĐẠT: WinForms UC-15 — hai trang, form thêm/sửa/ngừng, tồn thật, lý do, số âm và bảng trống.");
    }

    /// <summary>Hiển thị form thử ngoài màn hình để kiểm tra bố cục thật trước khi lưu.</summary>
    private static void ChupForm(Form form, string ten)
    {
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-2400, -1400);
        form.Show();
        Application.DoEvents();
        Chup(form, ten);
    }

    /// <summary>Lưu ảnh kiểm chứng trong obj, không tạo tài liệu hoặc dữ liệu mẫu mới.</summary>
    private static void Chup(Form form, string ten)
    {
        string thuMuc = "BackEnd/KiemThu/UC15_QuanLyBanh/obj/DoiChieu";
        Directory.CreateDirectory(thuMuc);
        using Bitmap anh = new(form.Width, form.Height);
        form.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
        anh.Save(Path.Combine(thuMuc, ten));
    }

    /// <summary>Tìm control theo tên trên giao diện thật.</summary>
    private static T Tim<T>(Control goc, string ten) where T : Control
    {
        return (T)goc.Controls.Find(ten, true).Single();
    }

    /// <summary>Chờ tải ban đầu có giới hạn, không khóa luồng giao diện.</summary>
    private static async Task ChoAsync(Func<bool> dieuKien)
    {
        for (int lan = 0; lan < 100; lan++)
        {
            if (dieuKien()) return;
            await Task.Delay(100);
        }
        throw new InvalidOperationException("Hết thời gian chờ giao diện bánh.");
    }

    /// <summary>Dừng tại đúng trường hợp có sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
