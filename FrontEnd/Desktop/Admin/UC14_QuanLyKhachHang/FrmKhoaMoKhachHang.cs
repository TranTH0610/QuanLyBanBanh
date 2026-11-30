using System.Net;
using LoViSong.Contracts.Requests.Admin.UC14_QuanLyKhachHang;
using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Desktop.ApiClients.Admin.UC14_QuanLyKhachHang;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;

/// <summary>Xác nhận khóa/mở; khóa bắt buộc lý do, xung đột phải tải lại.</summary>
internal sealed class FrmKhoaMoKhachHang : Form
{
    private readonly KhachQuanLyKhachHang khachApi;
    private readonly PhanHoiKhachHang khachHang;
    private readonly CancellationTokenSource huy = new();
    private readonly TextBox lyDo = new() { Multiline = true, MaxLength = 255, Dock = DockStyle.Fill };
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private readonly Button xacNhan;
    private readonly bool khoa;
    private bool dangLuu;
    private bool daGiaiPhong;

    /// <summary>Giữ trạng thái tại lúc mở hộp thoại để gửi kiểm tra cạnh tranh khi xác nhận.</summary>
    public FrmKhoaMoKhachHang(KhachQuanLyKhachHang api, PhanHoiKhachHang khach)
    {
        khachApi = api;
        khachHang = khach;
        khoa = khach.TrangThaiTaiKhoan == "ACTIVE";
        Text = khoa ? "Khóa tài khoản khách hàng" : "Mở tài khoản khách hàng";
        Size = new Size(600, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;
        Font = Theme.Body;
        Load += (_, _) => Theme.DinhDangONhap(this);
        Padding = new Padding(24);
        var noiDung = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        foreach (int chieuCao in new[] { 68, 28, 82, 62, 45 })
        {
            noiDung.RowStyles.Add(new RowStyle(SizeType.Absolute, chieuCao));
        }
        var ten = Theme.Label($"KH{khach.MaKhachHang} · {khach.HoTen}\n{(khoa ? "Xác nhận khóa tài khoản này?" : "Xác nhận mở lại tài khoản này?")}", 11, Theme.Ink, true);
        ten.Dock = DockStyle.Fill;
        var nhanLyDo = Theme.Label(khoa ? "Lý do khóa * (tối đa 255 ký tự)" : "Lý do mở (không bắt buộc)");
        nhanLyDo.Dock = DockStyle.Fill;
        lyDo.Name = "LyDoKhoaKhachHang";
        lyDo.AccessibleName = nhanLyDo.Text;
        thongBao.Name = "ThongBaoKhoaMoKhachHang";
        thongBao.Dock = DockStyle.Fill;
        xacNhan = Theme.Button(khoa ? "Xác nhận khóa" : "Xác nhận mở");
        xacNhan.Name = "XacNhanKhoaMoKhachHang";
        var huyBo = Theme.Button("Hủy", true);
        huyBo.DialogResult = DialogResult.Cancel;
        CancelButton = huyBo;
        var cacNut = Theme.Toolbar(xacNhan, huyBo);
        cacNut.Padding = Padding.Empty;
        cacNut.BackColor = BackColor;
        noiDung.Controls.Add(ten, 0, 0);
        noiDung.Controls.Add(nhanLyDo, 0, 1);
        noiDung.Controls.Add(lyDo, 0, 2);
        noiDung.Controls.Add(thongBao, 0, 3);
        noiDung.Controls.Add(cacNut, 0, 4);
        Controls.Add(noiDung);
        xacNhan.Click += async (_, _) => await LuuAsync();
        FormClosing += (_, suKien) =>
        {
            // Chờ phản hồi ghi để màn hình cha luôn tải lại đúng kết quả.
            if (dangLuu) suKien.Cancel = true;
        };
    }

    /// <summary>Chặn gửi lặp; giữ lý do khi lỗi, không tự ghi đè sau lỗi 409.</summary>
    internal async Task LuuAsync()
    {
        if (dangLuu || !xacNhan.Enabled) return;
        if (khoa && string.IsNullOrWhiteSpace(lyDo.Text))
        {
            thongBao.Text = "Vui lòng nhập lý do khóa tài khoản.";
            lyDo.Focus();
            return;
        }

        dangLuu = true;
        xacNhan.Enabled = false;
        thongBao.Text = "Đang lưu…";
        bool xungDot = false;
        bool thanhCong = false;
        try
        {
            await khachApi.DoiTrangThaiAsync(khachHang.MaKhachHang, new YeuCauKhoaMoKhachHang
            {
                KhoaTaiKhoan = khoa,
                LyDo = lyDo.Text.Trim(),
                TrangThaiTaiKhoanDaDoc = khachHang.TrangThaiTaiKhoan,
                TrangThaiHoSoDaDoc = khachHang.TrangThaiHoSo
            }, huy.Token);
            thanhCong = true;
        }
        catch (HttpRequestException loi)
        {
            xungDot = loi.StatusCode == HttpStatusCode.Conflict;
            thongBao.Text = loi.Message;
        }
        catch (Exception loi) when (loi is UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            thongBao.Text = loi is OperationCanceledException ? "Yêu cầu quá hạn. Vui lòng kiểm tra lại hồ sơ." : loi.Message;
        }
        finally
        {
            dangLuu = false;
            xacNhan.Enabled = !xungDot && !thanhCong;
        }

        if (thanhCong)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>Hủy tài nguyên của riêng hộp thoại.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !daGiaiPhong)
        {
            daGiaiPhong = true;
            huy.Cancel();
            huy.Dispose();
        }
        base.Dispose(disposing);
    }
}
