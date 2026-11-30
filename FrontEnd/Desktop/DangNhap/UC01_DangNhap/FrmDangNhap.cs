using System.Text.Json;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.Admin;
using LoViSong.Desktop.ApiClients.DungChung.UC01_DangNhap;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.DangNhap.UC01_DangNhap;

/// <summary>Màn hình đăng nhập quản lý qua API UC-01.</summary>
internal sealed class FrmDangNhap : Form
{
    private readonly KhachDangNhap _khachDangNhap;
    private readonly CancellationTokenSource _huyKhiDong = new();
    private readonly TextBox _tenDangNhap = new()
    {
        Name = "TenDangNhap",
        Dock = DockStyle.Fill,
        PlaceholderText = "Tài khoản quản lý",
        MaxLength = 50,
        AccessibleName = "Tên đăng nhập"
    };
    private readonly TextBox _matKhau = new()
    {
        Name = "MatKhau",
        Dock = DockStyle.Fill,
        UseSystemPasswordChar = true,
        AccessibleName = "Mật khẩu"
    };
    private readonly Button _nutDangNhap = Theme.Button("Đăng nhập");
    private readonly Label _thongBao = Theme.Label(
        "Dùng tài khoản quản lý đã được cấp.", 9, Theme.Muted);
    private bool _dangXuLy;

    /// <summary>Khởi tạo form hồng–trắng và nhận khách API dùng chung cho lần đăng nhập.</summary>
    public FrmDangNhap(KhachDangNhap? khachDangNhap = null)
    {
        _khachDangNhap = khachDangNhap ?? new KhachDangNhap();
        Text = "LÒ VI SÓNG — Đăng nhập quản lý";
        Font = Theme.Body;
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(940, 610);
        MinimumSize = new Size(900, 640);
        AutoScaleMode = AutoScaleMode.Dpi;

        TableLayoutPanel boCuc = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        boCuc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));
        boCuc.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53));
        boCuc.Controls.Add(TaoKhungThuongHieu(), 0, 0);
        boCuc.Controls.Add(TaoKhungDangNhap(), 1, 0);
        Controls.Add(boCuc);
        Load += (_, _) => Theme.DinhDangONhap(this);

        AcceptButton = _nutDangNhap;
        _nutDangNhap.Click += XuLyNhanDangNhap;
    }

    /// <summary>Dựng phần ảnh và thương hiệu, giữ bố cục giao diện đã thống nhất.</summary>
    private static Panel TaoKhungThuongHieu()
    {
        Panel khung = new() { Dock = DockStyle.Fill, BackColor = Theme.Soft, Padding = new Padding(30) };
        Label tieuDe = Theme.Label("LÒ VI SÓNG", 26, Theme.DarkPink, true);
        tieuDe.Dock = DockStyle.Top;
        tieuDe.Height = 65;
        tieuDe.TextAlign = ContentAlignment.MiddleCenter;

        Label loiChao = Theme.Label("Một chút ngọt ngào,\nmột ngày thật xinh.", 20, Theme.DarkPink);
        loiChao.Dock = DockStyle.Bottom;
        loiChao.Height = 100;
        loiChao.TextAlign = ContentAlignment.MiddleCenter;

        PictureBox anhBanh = new()
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Theme.Soft,
            AccessibleName = "Bánh kem dâu tây"
        };
        string duongDanAnh = Path.Combine(AppContext.BaseDirectory, "Resources", "Images", "strawberry.jpg");
        if (File.Exists(duongDanAnh))
        {
            using Image anhGoc = Image.FromFile(duongDanAnh);
            anhBanh.Image = new Bitmap(anhGoc);
            anhBanh.Disposed += (_, _) => anhBanh.Image?.Dispose();
        }

        khung.Controls.Add(anhBanh);
        khung.Controls.Add(tieuDe);
        khung.Controls.Add(loiChao);
        return khung;
    }

    /// <summary>Dựng các ô nhập, nút gửi và vùng thông báo ngay trong form.</summary>
    private Panel TaoKhungDangNhap()
    {
        Panel khung = new() { Dock = DockStyle.Fill, Padding = new Padding(48, 50, 42, 35) };
        TableLayoutPanel bieuMau = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 9 };
        float[] chieuCaoHang = [28, 56, 65, 28, 44, 28, 50, 45];
        foreach (float chieuCao in chieuCaoHang)
        {
            bieuMau.RowStyles.Add(new RowStyle(SizeType.Absolute, chieuCao));
        }

        bieuMau.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bieuMau.Controls.Add(Theme.Label("KHÔNG GIAN QUẢN LÝ", 9, Theme.Pink, true), 0, 0);
        Label tieuDe = Theme.Label("Chào bạn, Lò đây!", 23, Theme.Ink, true);
        tieuDe.Dock = DockStyle.Fill;
        bieuMau.Controls.Add(tieuDe, 0, 1);

        Label moTa = Theme.Label("Ghé góc quản lý để bắt đầu một ngày\nlàm việc thật ngọt ngào.", 10, Theme.Muted);
        moTa.Dock = DockStyle.Fill;
        bieuMau.Controls.Add(moTa, 0, 2);
        bieuMau.Controls.Add(Theme.Label("Tên đăng nhập", 9, Theme.Ink, true), 0, 3);
        bieuMau.Controls.Add(_tenDangNhap, 0, 4);
        bieuMau.Controls.Add(Theme.Label("Mật khẩu", 9, Theme.Ink, true), 0, 5);
        bieuMau.Controls.Add(_matKhau, 0, 6);

        _nutDangNhap.Name = "NutDangNhap";
        _nutDangNhap.Dock = DockStyle.Fill;
        _thongBao.Name = "ThongBaoDangNhap";
        _thongBao.Dock = DockStyle.Fill;
        _thongBao.Padding = new Padding(0, 12, 0, 0);
        bieuMau.Controls.Add(_nutDangNhap, 0, 7);
        bieuMau.Controls.Add(_thongBao, 0, 8);
        khung.Controls.Add(bieuMau);
        return khung;
    }

    /// <summary>Gửi đăng nhập một lần; chỉ mở cửa sổ quản lý khi API trả phiên ADMIN.</summary>
    private async void XuLyNhanDangNhap(object? nguon, EventArgs suKien)
    {
        if (_dangXuLy)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_tenDangNhap.Text) || string.IsNullOrEmpty(_matKhau.Text))
        {
            HienThiLoi("Vui lòng nhập tên đăng nhập và mật khẩu.");
            return;
        }

        _dangXuLy = true;
        _nutDangNhap.Enabled = false;
        _thongBao.ForeColor = Theme.Muted;
        _thongBao.Text = "Đang đăng nhập…";

        try
        {
            PhanHoiDangNhap phien = await _khachDangNhap.DangNhapAsync(
                _tenDangNhap.Text, _matKhau.Text, _huyKhiDong.Token);

            if (_huyKhiDong.IsCancellationRequested)
            {
                return;
            }

            _matKhau.Clear();
            Hide();
            using FrmQuanLy quanLy = new(phien);
            quanLy.HienThiTaiKhoan(phien.TenDangNhap);
            quanLy.ShowDialog();
            Close();
        }
        catch (OperationCanceledException) when (_huyKhiDong.IsCancellationRequested)
        {
            // Form đã đóng; không cập nhật điều khiển hoặc mở cửa sổ từ phản hồi đến muộn.
        }
        catch (OperationCanceledException)
        {
            HienThiLoi("Máy chủ phản hồi chậm. Vui lòng thử lại.");
        }
        catch (HttpRequestException)
        {
            HienThiLoi("Không kết nối được máy chủ. Vui lòng thử lại.");
        }
        catch (JsonException)
        {
            HienThiLoi("Phản hồi đăng nhập không hợp lệ. Vui lòng thử lại.");
        }
        catch (InvalidOperationException loi)
        {
            HienThiLoi(loi.Message);
        }
        finally
        {
            _dangXuLy = false;
            if (!IsDisposed)
            {
                _nutDangNhap.Enabled = true;
            }
        }
    }

    /// <summary>Thông báo lỗi tại form và giữ dữ liệu nhập để người dùng sửa.</summary>
    private void HienThiLoi(string thongBao)
    {
        if (IsDisposed)
        {
            return;
        }

        _thongBao.ForeColor = Color.FromArgb(163, 38, 59);
        _thongBao.Text = thongBao;
    }

    /// <summary>Hủy yêu cầu chờ và giải phóng phiên khi form được đóng.</summary>
    protected override void OnFormClosed(FormClosedEventArgs suKien)
    {
        _huyKhiDong.Cancel();
        _khachDangNhap.Dispose();
        base.OnFormClosed(suKien);
    }
}
