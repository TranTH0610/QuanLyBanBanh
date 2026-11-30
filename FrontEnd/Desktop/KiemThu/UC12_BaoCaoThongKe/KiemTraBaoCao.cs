using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.Admin.UC12_BaoCaoThongKe;

namespace LoViSong.Desktop.KiemThu.UC12_BaoCaoThongKe;

/// <summary>Kiểm tra riêng giao diện báo cáo bằng API thật, không chạy bộ kiểm tra UI toàn bộ.</summary>
internal static class KiemTraBaoCao
{
    /// <summary>Chạy message loop STA với cửa sổ thử ngoài vùng làm việc.</summary>
    public static void Chay()
    {
        using Form chu = new()
        {
            ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
            Location = new Point(-2400, -1400), Size = new Size(1250, 880)
        };
        chu.Shown += async (_, _) =>
        {
            try { await KiemTraAsync(chu); }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT WinForms UC-12: " + loi.Message);
                Environment.ExitCode = 1;
            }
            finally { chu.Close(); }
        };
        Application.Run(chu);
    }

    /// <summary>Kiểm tra tải, tám trạng thái, xếp hạng, kỳ trống, ngày sai và phiên đăng nhập.</summary>
    private static async Task KiemTraAsync(Form chu)
    {
        var phien = JsonSerializer.Deserialize<PhanHoiDangNhap>(Environment.GetEnvironmentVariable("LOVISONG_PHIEN_ADMIN")!)!;
        using UcBaoCao trang = new(phien) { Dock = DockStyle.Fill };
        chu.Controls.Add(trang);
        await ChoAsync(() => trang.Controls.Find("OrderStatusGrid", true).Length == 1);
        var nutXem = Tim<Button>(trang, "ApplyReportFilter");
        var nhanThongBao = Tim<Label>(trang, "ThongBaoBaoCao");
        BaoDam(nutXem.Bottom <= nutXem.Parent!.ClientSize.Height && nhanThongBao.Height >= nhanThongBao.Font.Height,
            "Nút xem và thông báo không được cắt chiều cao.");
        var tuNgay = Tim<DateTimePicker>(trang, "ReportFrom");
        var denNgay = Tim<DateTimePicker>(trang, "ReportTo");
        tuNgay.Value = new DateTime(2040, 2, 1);
        denNgay.Value = new DateTime(2040, 2, 2);
        await trang.TaiAsync();
        var trangThai = Tim<DataGridView>(trang, "OrderStatusGrid");
        var banChay = Tim<DataGridView>(trang, "BestSellerGrid");
        BaoDam(trangThai.Rows.Count == 8 && trangThai.Rows.Cast<DataGridViewRow>().All(h => Convert.ToInt32(h.Cells[1].Value) == 1),
            "Bảng phải đủ tám trạng thái, lấy số liệu thật.");
        BaoDam(banChay.Rows.Count == 2 && banChay.Rows.Cast<DataGridViewRow>().Sum(h => Convert.ToInt32(h.Cells[1].Value)) == 2,
            "Bảng bánh phải theo ngày thu đủ, không tính phiếu trùng hoặc đơn thiếu tiền.");
        BaoDam(trangThai.ReadOnly && banChay.ReadOnly, "Các bảng báo cáo phải chỉ đọc.");
        string thuMuc = "BackEnd/KiemThu/UC12_BaoCaoThongKe/obj/DoiChieu";
        Directory.CreateDirectory(thuMuc);
        using (Bitmap anh = new(chu.Width, chu.Height))
        {
            chu.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
            anh.Save(Path.Combine(thuMuc, "WinForms-BaoCao.png"));
        }

        tuNgay.Value = new DateTime(2040, 2, 3);
        await trang.TaiAsync();
        BaoDam(Tim<Label>(trang, "ThongBaoBaoCao").Text.StartsWith("Ngày bắt đầu")
            && trang.Controls.Find("OrderStatusGrid", true).Length == 0, "Ngày sai phải báo lỗi và bỏ số liệu cũ.");
        tuNgay.Value = new DateTime(2039, 2, 1);
        denNgay.Value = new DateTime(2039, 2, 2);
        await trang.TaiAsync();
        BaoDam(Tim<DataGridView>(trang, "OrderStatusGrid").Rows.Cast<DataGridViewRow>().All(h => Convert.ToInt32(h.Cells[1].Value) == 0)
            && Tim<DataGridView>(trang, "BestSellerGrid").Rows.Count == 0, "Kỳ trống phải hiện 0 và bảng bánh trống.");
        tuNgay.Value = new DateTime(2040, 2, 1);
        denNgay.Value = new DateTime(2040, 2, 2);
        await trang.TaiAsync();
        BaoDam(Tim<DataGridView>(trang, "BestSellerGrid").Rows.Count == 2, "Đổi kỳ phải tải lại đúng dữ liệu.");

        using UcBaoCao chuaDangNhap = new() { Dock = DockStyle.Fill };
        chu.Controls.Remove(trang);
        chu.Controls.Add(chuaDangNhap);
        await ChoAsync(() => Tim<Label>(chuaDangNhap, "ThongBaoBaoCao").Text.Contains("đăng nhập lại"));
        BaoDam(chuaDangNhap.Controls.Find("OrderStatusGrid", true).Length == 0, "Chưa đăng nhập không được hiện báo cáo mẫu.");
        Console.WriteLine("ĐẠT: 8 trường hợp Windows Forms UC-12 với API thật.");
    }

    /// <summary>Tìm control thật theo tên màn hình.</summary>
    private static T Tim<T>(Control goc, string ten) where T : Control
    {
        return (T)goc.Controls.Find(ten, true).Single();
    }

    /// <summary>Chờ có giới hạn, không chặn luồng giao diện.</summary>
    private static async Task ChoAsync(Func<bool> dieuKien)
    {
        for (int lan = 0; lan < 100; lan++)
        {
            if (dieuKien()) return;
            await Task.Delay(100);
        }
        throw new InvalidOperationException("Hết thời gian chờ màn hình báo cáo.");
    }

    /// <summary>Dừng đúng trường hợp có sai lệch.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
