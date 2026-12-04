using LoViSong.Desktop.Admin;
using LoViSong.Desktop.DangNhap.UC01_DangNhap;
using LoViSong.Desktop.DungChung;
using LoViSong.Desktop.KiemThu.UC01_DangNhap;
using LoViSong.Desktop.KiemThu.UC10_DoiSoatCOD;
using LoViSong.Desktop.KiemThu.UC11_QuanLyNhanVien;
using LoViSong.Desktop.KiemThu.UC12_BaoCaoThongKe;
using LoViSong.Desktop.KiemThu.UC14_QuanLyKhachHang;
using LoViSong.Desktop.KiemThu.UC15_QuanLyBanh;
using LoViSong.Desktop.KiemThu.GiaoDien;

namespace LoViSong.Desktop;

internal static class Program
{
    /// <summary>Khởi động ứng dụng Windows Forms hoặc chế độ kiểm tra được chỉ định.</summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length == 1 && args[0] == "--kiem-tra-tong-quan")
        {
            KiemTraTongQuan.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-bo-cuc-desktop")
        {
            KiemTraBoCucDesktop.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-banh")
        {
            KiemTraBanh.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-khach-hang")
        {
            KiemTraKhachHang.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-bao-cao")
        {
            KiemTraBaoCao.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-nhan-vien")
        {
            KiemTraNhanVien.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-doi-soat")
        {
            KiemTraDoiSoatCOD.Chay();
            return;
        }
        if (args.Length == 1 && args[0] == "--kiem-tra-dang-nhap")
        {
            try
            {
                KiemTraDangNhap.Chay();
            }
            catch (Exception loi)
            {
                Console.Error.WriteLine("KHÔNG ĐẠT: " + loi.GetType().Name);
                Environment.ExitCode = 1;
            }

            return;
        }
        if (args.Length == 1 && args[0] == "--layout-test")
        {
            try { UiLayoutChecks.Run(); }
            catch (Exception error) { Console.Error.WriteLine(error); Environment.ExitCode=1; }
            return;
        }
        if ((args.Length == 2 || args.Length == 4) && args[0] == "--snapshot")
        {
            Directory.CreateDirectory(args[1]);
            using var form = new FrmQuanLy();
            if (args.Length == 4)
                form.ClientSize=new Size(int.Parse(args[2]),int.Parse(args[3]));
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-2400, -1400);
            form.Show();
            foreach (var page in new[] { "overview", "cakes", "stock", "staff", "customers", "cod", "reports" })
            {
                form.ShowPage(page);
                Application.DoEvents();
                using var bitmap = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(args[1], "winforms-" + page + ".png"));
            }
            form.Close();
            using var login = new FrmDangNhap();
            login.ShowInTaskbar = false;
            login.StartPosition = FormStartPosition.Manual;
            login.Location = new Point(-2400, -1400);
            login.Show();
            Application.DoEvents();
            using (var bitmap = new Bitmap(login.Width, login.Height))
            {
                login.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(args[1], "winforms-login.png"));
            }
            login.Close();
            using var editor = new EditorDialog("Điều chỉnh tồn bánh", "Strawberry Cloud · Hiện có 18 · Đang giữ 1", [new("change", "Số lượng thay đổi", "5", true), new("reason", "Lý do điều chỉnh", "Nhập thêm bánh thành phẩm.", true, null, true)], _ => null);
            editor.ShowInTaskbar = false;
            editor.StartPosition = FormStartPosition.Manual;
            editor.Location = new Point(-2400, -1400);
            editor.Show();
            Application.DoEvents();
            using (var bitmap = new Bitmap(editor.Width, editor.Height))
            {
                editor.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(args[1], "winforms-stock-dialog.png"));
            }
            editor.Close();
            return;
        }
        if (args.Length == 1 && args[0] == "--self-test")
        {
            DesignData.SelfTest();
            return;
        }
        Application.Run(new FrmDangNhap());
    }
}
