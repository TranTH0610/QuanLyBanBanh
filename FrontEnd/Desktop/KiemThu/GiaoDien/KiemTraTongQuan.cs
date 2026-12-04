using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.Admin;
using LoViSong.Desktop.Admin.UC12_BaoCaoThongKe;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.KiemThu.GiaoDien;

/// <summary>Chỉ kiểm tra Tổng quan/Báo cáo và font bằng HTTP thử cục bộ; không ghi database.</summary>
internal static class KiemTraTongQuan
{
    /// <summary>Chạy WinForms STA và máy chủ phản hồi có kiểm soát để kiểm tra cùng kỳ/rỗng/lỗi.</summary>
    public static void Chay()
    {
        using var cong = new TcpListener(IPAddress.Loopback, 0);
        cong.Start();
        int soCong = ((IPEndPoint)cong.LocalEndpoint).Port;
        cong.Stop();
        string diaChiCu = Environment.GetEnvironmentVariable("LOVISONG_API_URL") ?? "";
        Environment.SetEnvironmentVariable("LOVISONG_API_URL", $"http://127.0.0.1:{soCong}");
        using var mayChu = new HttpListener();
        mayChu.Prefixes.Add($"http://127.0.0.1:{soCong}/");
        mayChu.Start();
        using var huy = new CancellationTokenSource();
        var cacKhoangNgay = new ConcurrentQueue<(DateTime Tu, DateTime Den)>();
        int tinhHuong = 0;
        var phucVu = Task.Run(async () =>
        {
            while (!huy.IsCancellationRequested)
            {
                HttpListenerContext ketNoi;
                try { ketNoi = await mayChu.GetContextAsync().WaitAsync(huy.Token); }
                catch (OperationCanceledException) { break; }
                var truyVan = ketNoi.Request.QueryString;
                DateTime tuNgay = DateTimeOffset.Parse(truyVan["TuNgay"]!).LocalDateTime.Date;
                DateTime denNgay = DateTimeOffset.Parse(truyVan["DenNgay"]!).LocalDateTime.Date;
                cacKhoangNgay.Enqueue((tuNgay, denNgay));
                object phanHoi = tinhHuong == 2 ? new { title = "Không tải được dữ liệu thử." } : TaoBaoCao(tuNgay, denNgay, tinhHuong == 1);
                byte[] noiDung = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(phanHoi, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                ketNoi.Response.StatusCode = tinhHuong == 2 ? 503 : 200;
                ketNoi.Response.ContentType = "application/json; charset=utf-8";
                ketNoi.Response.ContentLength64 = noiDung.Length;
                await ketNoi.Response.OutputStream.WriteAsync(noiDung);
                ketNoi.Response.Close();
            }
        });
        using var form = new Form
        {
            ClientSize = new Size(1120, 850), ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual, Location = new Point(-2400, -1800)
        };
        form.Shown += async (_, _) =>
        {
            try
            {
                var phien = new PhanHoiDangNhap
                {
                    VaiTro = "ADMIN", MaTaiKhoan = 1, TenDangNhap = "AdminThu",
                    MaTruyCap = "token-chi-dung-voi-may-chu-thu", HetHanLuc = DateTimeOffset.UtcNow.AddMinutes(10)
                };
                using var tongQuan = new UcTongQuan(phien) { Dock = DockStyle.Fill };
                form.Controls.Add(tongQuan);
                await ChoAsync(() => Tim<Button>(tongQuan, "CapNhatTongQuan").Enabled);
                BaoDam(cacKhoangNgay.Count == 8, "Tổng quan phải đọc một báo cáo cả kỳ và bảy báo cáo ngày.");
                var khoang = cacKhoangNgay.ToArray();
                BaoDam(khoang[0] == (DateTime.Today.AddDays(-6), DateTime.Today)
                    && khoang.Skip(1).Select(muc => muc.Tu).Distinct().Count() == 7, "Kỳ tổng hợp/ngày phải đúng 7 ngày gần nhất.");
                var giaTriTongQuan = CacChu(Tim<Control>(tongQuan, "ChiSoBaoCao"));
                BaoDam(giaTriTongQuan.Contains("1.070.000 ₫") && giaTriTongQuan.Contains("9") && giaTriTongQuan.Contains("3"), "Phải dùng số API thay cho 730.000/8/2 mẫu.");
                BaoDam(Tim<DataGridView>(tongQuan, "TrangThaiDonTongQuan").Rows.Count == 8, "Trạng thái phải lấy từ API.");
                BaoDam(Tim<BieuDoDoanhThu>(tongQuan, "BieuDoDoanhThuTongQuan").AccessibleDescription!.Contains("340.000 ₫"), "Biểu đồ phải dùng doanh thu ngày thực tế.");
                foreach (int rong in new[] { 1120, 1360 })
                {
                    // Trừ chiều rộng sidebar của FrmQuanLy để kiểm tra đúng không gian trang thực tế.
                    form.ClientSize = new Size(rong - 245, 850);
                    Application.DoEvents();
                    KiemTraChu(tongQuan);
                    Chup(form, "TongQuan-" + rong);
                }
                form.Controls.Remove(tongQuan);
                using var baoCao = new UcBaoCao(phien) { Dock = DockStyle.Fill };
                form.Controls.Add(baoCao);
                await ChoAsync(() => Tim<Button>(baoCao, "ApplyReportFilter").Enabled);
                BaoDam(giaTriTongQuan.SequenceEqual(CacChu(Tim<Control>(baoCao, "ChiSoBaoCao"))), "Bốn chỉ số và nhãn phải giống nhau khi cùng kỳ.");
                BaoDam(cacKhoangNgay.Last() == khoang[0], "Báo cáo mặc định phải gửi cùng khoảng ngày Tổng quan.");
                foreach (var nhan in CacCon(baoCao).OfType<Label>())
                {
                    BaoDam(nhan.Font.FontFamily.Name == "Segoe UI" && !nhan.Font.Underline, "Chữ phải dùng Segoe UI, không định dạng gạch chân.");
                }
                Chup(form, "BaoCao-Font");
                form.Controls.Remove(baoCao);
                form.Controls.Add(tongQuan);
                tinhHuong = 1;
                await tongQuan.TaiAsync();
                BaoDam(Tim<DataGridView>(tongQuan, "BanhBanChayTongQuan").Rows.Count == 0
                    && !CacChu(tongQuan).Contains("1.070.000 ₫"), "Kỳ rỗng phải bỏ số liệu cũ.");
                tinhHuong = 2;
                await tongQuan.TaiAsync();
                BaoDam(Tim<Panel>(tongQuan, "NoiDungTongQuan").Controls.Count == 0
                    && Tim<Label>(tongQuan, "ThongBaoTongQuan").Text.Contains("Không tải"), "Lỗi phải bỏ dữ liệu cũ và cho tải lại.");
                tinhHuong = 0;
                await tongQuan.TaiAsync();
                BaoDam(CacChu(tongQuan).Contains("1.070.000 ₫"), "Thử lại phải tải được số liệu mới.");
                using var chuaDangNhap = new UcTongQuan();
                await chuaDangNhap.TaiAsync();
                BaoDam(Tim<Label>(chuaDangNhap, "ThongBaoTongQuan").Text.Contains("đăng nhập lại"), "Thiếu phiên không được hiện dữ liệu mẫu.");
                Console.WriteLine("ĐẠT: cùng kỳ/cùng chỉ số, bảy ngày doanh thu, rỗng/lỗi/thử lại/thiếu phiên, font và ảnh 1120/1360px.");
            }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT Tổng quan: " + loi.Message);
                Console.Error.WriteLine(loi.StackTrace);
                Environment.ExitCode = 1;
            }
            finally { form.Close(); }
        };
        try { Application.Run(form); }
        finally
        {
            huy.Cancel();
            phucVu.GetAwaiter().GetResult();
            Environment.SetEnvironmentVariable("LOVISONG_API_URL", diaChiCu.Length == 0 ? null : diaChiCu);
        }
    }

    /// <summary>Phản hồi thử Unicode/số liệu đã biết; cả kỳ và từng ngày có tổng khớp nhau.</summary>
    private static PhanHoiBaoCao TaoBaoCao(DateTime tuNgay, DateTime denNgay, bool rong)
    {
        var ketQua = new PhanHoiBaoCao
        {
            DonTheoTrangThai = new[] { "CHO_XAC_NHAN", "DA_XAC_NHAN", "DANG_LAM", "DANG_GIAO", "GIAO_THAT_BAI", "HOAN_THANH", "DA_HUY", "TU_CHOI" }
                .ToDictionary(trangThai => trangThai, _ => 0)
        };
        if (rong) return ketQua;
        ketQua.TongDonTaoTrongKy = 9;
        ketQua.SoDonDaThuCOD = 3;
        ketQua.TongSoBanhDaBan = 3;
        ketQua.DoanhThuThucThu = tuNgay != denNgay ? 1070000m
            : tuNgay == DateTime.Today ? 340000m : tuNgay == DateTime.Today.AddDays(-1) ? 310000m
            : tuNgay == DateTime.Today.AddDays(-2) ? 420000m : 0m;
        ketQua.DonTheoTrangThai["CHO_XAC_NHAN"] = 6;
        ketQua.DonTheoTrangThai["HOAN_THANH"] = 3;
        ketQua.BanhBanChay.Add(new() { MaBanh = 1, TenBanh = "Bánh dâu – Lò Vi Sóng", SoLuongDaBan = 3, DoanhSoBanh = 995000m });
        return ketQua;
    }

    /// <summary>Đối chiếu chiều rộng chữ với cột/thẻ thực tế để không bỏ sót phần bị che bởi cha.</summary>
    private static void KiemTraChu(Control goc)
    {
        foreach (var bang in CacCon(goc).OfType<DataGridView>())
        {
            foreach (DataGridViewColumn cot in bang.Columns)
            {
                var kieuChu = cot.HeaderCell.InheritedStyle;
                int chieuRong = TextRenderer.MeasureText(cot.HeaderText, kieuChu.Font ?? Theme.Body).Width;
                BaoDam(chieuRong + kieuChu.Padding.Horizontal <= cot.Width, "Tiêu đề cột bị cắt: " + cot.HeaderText);
            }
        }
        var chiSo = Tim<Control>(goc, "ChiSoBaoCao");
        foreach (var nhan in CacCon(chiSo).OfType<Label>().Where(nhan => nhan.Font.Bold))
        {
            BaoDam(TextRenderer.MeasureText(nhan.Text, nhan.Font).Width <= nhan.ClientSize.Width,
                "Chỉ số bị cắt: " + nhan.Text);
            BaoDam(nhan.Right <= nhan.Parent!.ClientSize.Width - nhan.Parent.Padding.Right,
                "Chỉ số vượt mép thẻ: " + nhan.Text);
        }
    }

    /// <summary>Tìm control theo tên, kể cả trong thẻ lồng nhau.</summary>
    private static T Tim<T>(Control goc, string ten) where T : Control
    {
        return (T)goc.Controls.Find(ten, true).Single();
    }

    /// <summary>Thu nhãn theo đúng thứ tự để đối chiếu hai màn hình dùng cùng cách trình bày.</summary>
    private static string[] CacChu(Control goc)
    {
        return CacCon(goc).OfType<Label>().Select(nhan => nhan.Text).ToArray();
    }

    /// <summary>Duyệt control con mà không thay đổi giao diện.</summary>
    private static IEnumerable<Control> CacCon(Control goc)
    {
        foreach (Control con in goc.Controls)
        {
            yield return con;
            foreach (var chau in CacCon(con)) yield return chau;
        }
    }

    /// <summary>Chờ yêu cầu HTTP hoàn tất, không chặn message loop.</summary>
    private static async Task ChoAsync(Func<bool> dieuKien)
    {
        for (int lan = 0; lan < 100; lan++)
        {
            if (dieuKien()) return;
            await Task.Delay(50);
        }
        throw new InvalidOperationException("Hết thời gian chờ dữ liệu Tổng quan.");
    }

    /// <summary>Lưu ảnh native kiểm tra dấu tiếng Việt, số tiền và độ rộng control.</summary>
    private static void Chup(Form form, string ten)
    {
        string thuMuc = "FrontEnd/Desktop/obj/SuaTongQuan/AnhKiemTra";
        Directory.CreateDirectory(thuMuc);
        using var anh = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
        anh.Save(Path.Combine(thuMuc, ten + ".png"));
    }

    /// <summary>Dừng kiểm tra đúng tại sai lệch được phát hiện.</summary>
    private static void BaoDam(bool dung, string thongBao)
    {
        if (!dung) throw new InvalidOperationException(thongBao);
    }
}
