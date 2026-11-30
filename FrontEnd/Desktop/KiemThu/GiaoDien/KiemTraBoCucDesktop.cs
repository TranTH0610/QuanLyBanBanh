using LoViSong.Desktop.Admin;
using LoViSong.Desktop.Admin.UC10_DoiSoatCOD;
using LoViSong.Desktop.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;
using LoViSong.Desktop.Admin.UC15_QuanLyBanh;
using LoViSong.Desktop.ApiClients.Admin.UC10_DoiSoatCOD;
using LoViSong.Desktop.ApiClients.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.ApiClients.Admin.UC14_QuanLyKhachHang;
using LoViSong.Desktop.ApiClients.Admin.UC15_QuanLyBanh;
using LoViSong.Desktop.DangNhap.UC01_DangNhap;
using LoViSong.Desktop.DungChung;
using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;

namespace LoViSong.Desktop.KiemThu.GiaoDien;

/// <summary>Chỉ kiểm tra bố cục và vẽ control; không đăng nhập, gọi nghiệp vụ hoặc ghi database.</summary>
internal static class KiemTraBoCucDesktop
{
    private const string ThuMucAnh = "FrontEnd/Desktop/obj/ChinhGiaoDien/AnhKiemTra";

    /// <summary>Kiểm tra mọi trang và các kiểu hộp thoại dùng chung ở hai kích thước cửa sổ.</summary>
    public static void Chay()
    {
        try
        {
            Directory.CreateDirectory(ThuMucAnh);
            using var form = new FrmQuanLy();
            AnCuaSo(form);
            form.Show();
            foreach (int chieuRong in new[] { 1360, 1120 })
            {
                form.ClientSize = new Size(chieuRong, 850);
                foreach (string trang in new[] { "overview", "cakes", "stock", "staff", "customers", "cod", "reports" })
                {
                    form.ShowPage(trang);
                    Application.DoEvents();
                    DienBangMinhHoa(form, trang);
                    KiemTraO(form);
                    Chup(form, trang + "-" + chieuRong);
                }
            }
            form.Close();
            using var dangNhap = new FrmDangNhap();
            XemForm(dangNhap, "dang-nhap");
            using var khachBanh = new KhachQuanLyBanh(null);
            using var themBanh = new FrmBanh(khachBanh, null,
                new List<PhanHoiDanhMucBanh> { new() { MaDanhMuc = 1, TenDanhMuc = "Bánh kem" } });
            XemForm(themBanh, "them-banh");
            using var dieuChinh = new FrmBanh(khachBanh, new PhanHoiQuanLyBanh
            {
                MaBanh = 1, TenBanh = "Strawberry Cloud", SoLuongHienCo = 18, SoLuongDangGiu = 1
            }, new(), true);
            XemForm(dieuChinh, "dieu-chinh-ton");
            using var khachNhanVien = new KhachQuanLyNhanVien(null);
            using var nhanVien = new FrmNhanVien(khachNhanVien, null);
            XemForm(nhanVien, "nhan-vien");
            using var khachKhachHang = new KhachQuanLyKhachHang(null);
            using var khoaKhach = new FrmKhoaMoKhachHang(khachKhachHang, new PhanHoiKhachHang
            {
                MaKhachHang = 1, HoTen = "Nguyễn An Nhiên", TrangThaiTaiKhoan = "ACTIVE", TrangThaiHoSo = "NORMAL"
            });
            XemForm(khoaKhach, "khoa-khach");
            Console.WriteLine("ĐẠT: bố cục 7 trang ở 1360/1120px và 5 hộp thoại; ô nhập/nút không cắt chiều cao.");
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("KHÔNG ĐẠT bố cục Desktop: " + loi.Message);
            Console.Error.WriteLine(loi.StackTrace);
            Environment.ExitCode = 1;
        }
    }

    /// <summary>Mở form ngoài vùng làm việc, kiểm tra rồi đóng; không gửi biểu mẫu.</summary>
    private static void XemForm(Form form, string ten)
    {
        AnCuaSo(form);
        form.Show();
        Application.DoEvents();
        KiemTraO(form);
        Chup(form, ten);
        form.Close();
    }

    /// <summary>Đặt cửa sổ thử ngoài màn hình để không chiếm chỗ người dùng.</summary>
    private static void AnCuaSo(Form form)
    {
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-2600, -1800);
    }

    /// <summary>Chỉ điền hàng hiển thị trong tiến trình kiểm tra để kiểm chứng bảng dài/ngắn, không ghi dữ liệu.</summary>
    private static void DienBangMinhHoa(Control goc, string trang)
    {
        foreach (var bang in CacCon(goc).OfType<DataGridView>())
        {
            if (bang.Rows.Count > 0) continue;
            if (trang == "stock")
            {
                foreach (var banh in DesignData.Cakes)
                {
                    bang.Rows.Add(banh.Name, banh.Stock, banh.Reserved, banh.Available, banh.Available > 0 ? "Còn bánh" : "Chưa sẵn sàng để bán");
                }
            }
            else if (trang == "cakes") bang.Rows.Add("Strawberry Cloud", "285.000 ₫", 17, "Đang bán");
            else if (trang == "cod")
            {
                bang.Rows.Add("LVS1030", "Lê Gia Huy", "310.000 ₫", "300.000 ₫", "-10.000 ₫", "Thiếu tiền");
                bang.Rows.Add("LVS1031", "Lê Gia Huy", "420.000 ₫", "Chưa bàn giao", "—", "Chưa bàn giao");
            }
            else if (trang == "customers") bang.Rows.Add("Nguyễn An Nhiên", "0901234567\nannhien@example.test", 4, "Hoạt động");
            else if (trang == "staff") bang.Rows.Add("Nguyễn Thu Hà", "0902345678", "nhanvien01", "Nhân viên cửa hàng", "Hoạt động");
            bang.ClearSelection();
        }
    }

    /// <summary>Kiểm tra control native nằm gọn trong khung mới và thanh công cụ không cắt nút.</summary>
    private static void KiemTraO(Control goc)
    {
        foreach (var con in CacCon(goc))
        {
            if (con is KhungNhapLieu khung)
            {
                var o = khung.Controls.Cast<Control>().First(control => control is not Label);
                if (khung.Height < 32 || o.Top < 0 || o.Bottom > khung.ClientSize.Height)
                {
                    throw new InvalidOperationException($"Ô nhập bị cắt: {o.Name}/{o.AccessibleName} · {khung.Height}/{o.Bounds}");
                }
            }
            if (con is NutBoGoc && con.Parent is FlowLayoutPanel thanh && con.Bottom > thanh.ClientSize.Height)
            {
                throw new InvalidOperationException("Nút bị cắt: " + con.Text);
            }
        }
    }

    /// <summary>Duyệt control lồng nhau, vẫn kiểm tra ô gốc trong khung bo góc.</summary>
    private static IEnumerable<Control> CacCon(Control goc)
    {
        foreach (Control con in goc.Controls)
        {
            yield return con;
            foreach (var chau in CacCon(con)) yield return chau;
        }
    }

    /// <summary>Lưu ảnh native để kiểm tra chữ, viền, khoảng cách và xuống hàng.</summary>
    private static void Chup(Form form, string ten)
    {
        using var anh = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(anh, new Rectangle(Point.Empty, anh.Size));
        anh.Save(Path.Combine(ThuMucAnh, ten + ".png"));
    }
}
