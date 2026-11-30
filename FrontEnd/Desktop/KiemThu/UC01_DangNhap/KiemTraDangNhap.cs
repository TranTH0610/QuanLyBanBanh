using LoViSong.Desktop.Admin;
using LoViSong.Desktop.DangNhap.UC01_DangNhap;

namespace LoViSong.Desktop.KiemThu.UC01_DangNhap;

/// <summary>Kiểm tra riêng form UC-01 native với API và tài khoản tạm của bộ kiểm tra.</summary>
internal static class KiemTraDangNhap
{
    private static int _soTruongHopDat;

    /// <summary>Kiểm tra nhập liệu, lỗi, giới hạn vai trò và mở cửa sổ quản lý sau xác thực.</summary>
    public static void Chay()
    {
        string tienTo = Environment.GetEnvironmentVariable("LOVISONG_KIEM_THU_TIEN_TO")
            ?? throw new InvalidOperationException("Thiếu cấu hình tài khoản kiểm tra tạm.");
        string matKhau = Environment.GetEnvironmentVariable("LOVISONG_KIEM_THU_MAT_KHAU")
            ?? throw new InvalidOperationException("Thiếu cấu hình mật khẩu kiểm tra tạm.");
        Exception? loiKiemTra = null;

        using (FrmDangNhap form = TaoFormKiemTra())
        {
            form.Shown += async (_, _) =>
            {
                try
                {
                    TimDieuKhien<Button>(form, "NutDangNhap").PerformClick();
                    BaoDam(TimDieuKhien<Label>(form, "ThongBaoDangNhap").Text.Contains("Vui lòng nhập"),
                        "Form phải báo khi thiếu thông tin.");
                    _soTruongHopDat++;

                    await KiemTraLoiAsync(form, tienTo + "ADMIN", "sai_mat_khau", "không đúng");
                    await KiemTraLoiAsync(form, tienTo + "LOCKED", matKhau, "bị khóa");
                    await KiemTraLoiAsync(form, tienTo + "INACTIVE", matKhau, "ngừng hoạt động");
                    await KiemTraLoiAsync(form, tienTo + "NHAN_VIEN", matKhau, "giao diện Web");
                }
                catch (Exception loi)
                {
                    loiKiemTra = loi;
                }
                finally
                {
                    form.Close();
                }
            };
            Application.Run(form);
        }

        if (loiKiemTra is not null)
        {
            throw loiKiemTra;
        }

        KiemTraMoQuanLy(tienTo + "ADMIN", matKhau);
        Console.WriteLine($"ĐẠT: {_soTruongHopDat} trường hợp đăng nhập Windows Forms.");
    }

    /// <summary>Dựng form thật ngoài vùng nhìn thấy để kiểm tra không bật cửa sổ trước người dùng.</summary>
    private static FrmDangNhap TaoFormKiemTra()
    {
        return new FrmDangNhap
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-3000, -3000)
        };
    }

    /// <summary>Gửi lỗi qua form thật và kiểm tra form giữ dữ liệu, bật lại nút gửi.</summary>
    private static async Task KiemTraLoiAsync(Form form, string tenDangNhap, string matKhau, string loiMongDoi)
    {
        TextBox oTen = TimDieuKhien<TextBox>(form, "TenDangNhap");
        TextBox oMatKhau = TimDieuKhien<TextBox>(form, "MatKhau");
        Button nutGui = TimDieuKhien<Button>(form, "NutDangNhap");
        oTen.Text = tenDangNhap;
        oMatKhau.Text = matKhau;
        nutGui.PerformClick();
        BaoDam(!nutGui.Enabled, "Nút gửi phải bị khóa khi chờ API.");

        for (int lanCho = 0; lanCho < 100 && !nutGui.Enabled; lanCho++)
        {
            await Task.Delay(100);
        }

        BaoDam(nutGui.Enabled, "Nút gửi không được bật lại sau phản hồi.");
        BaoDam(TimDieuKhien<Label>(form, "ThongBaoDangNhap").Text.Contains(loiMongDoi),
            "Thông báo lỗi đăng nhập không đúng.");
        BaoDam(oTen.Text == tenDangNhap && oMatKhau.Text == matKhau, "Form phải giữ dữ liệu khi lỗi.");
        BaoDam(!Application.OpenForms.OfType<FrmQuanLy>().Any(), "Không được mở quản lý khi đăng nhập lỗi.");
        _soTruongHopDat++;
    }

    /// <summary>Chỉ phiên ADMIN thật mới mở quản lý và hiển thị đúng tên từ API.</summary>
    private static void KiemTraMoQuanLy(string tenDangNhap, string matKhau)
    {
        using FrmDangNhap form = TaoFormKiemTra();
        using System.Windows.Forms.Timer theoDoi = new() { Interval = 100 };
        bool daMoDungQuanLy = false;
        DateTime hanCho = DateTime.UtcNow.AddSeconds(15);
        theoDoi.Tick += (_, _) =>
        {
            FrmQuanLy? quanLy = Application.OpenForms.OfType<FrmQuanLy>().FirstOrDefault();
            if (quanLy is not null)
            {
                daMoDungQuanLy = TimDieuKhien<Label>(quanLy, "TaiKhoanDangNhap").Text.Contains(tenDangNhap);
                quanLy.Close();
            }
            else if (DateTime.UtcNow >= hanCho)
            {
                form.Close();
            }
        };
        form.Shown += (_, _) =>
        {
            TimDieuKhien<TextBox>(form, "TenDangNhap").Text = tenDangNhap;
            TimDieuKhien<TextBox>(form, "MatKhau").Text = matKhau;
            theoDoi.Start();
            TimDieuKhien<Button>(form, "NutDangNhap").PerformClick();
        };
        Application.Run(form);
        BaoDam(daMoDungQuanLy, "Phiên ADMIN phải mở quản lý với đúng danh tính.");
        _soTruongHopDat++;
    }

    /// <summary>Tìm đúng điều khiển của form để thao tác như người dùng.</summary>
    private static T TimDieuKhien<T>(Control form, string ten) where T : Control
    {
        return form.Controls.Find(ten, true).OfType<T>().Single();
    }

    /// <summary>Dừng kiểm tra khi điều kiện thực tế không đúng mong đợi.</summary>
    private static void BaoDam(bool dieuKien, string thongBao)
    {
        if (!dieuKien)
        {
            throw new InvalidOperationException(thongBao);
        }
    }
}
