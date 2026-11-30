using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.ApiClients.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC11_QuanLyNhanVien;

/// <summary>Form tạo/sửa hồ sơ thật, không đổi tên đăng nhập hoặc đặt lại mật khẩu khi sửa.</summary>
internal sealed class FrmNhanVien : Form
{
    private readonly KhachQuanLyNhanVien khach;
    private readonly PhanHoiNhanVien? nhanVien;
    private readonly TextBox hoTen = new() { Name = "HoTen", MaxLength = 100 };
    private readonly TextBox dienThoai = new() { Name = "SoDienThoai", MaxLength = 15 };
    private readonly TextBox tenDangNhap = new() { Name = "TenDangNhap", MaxLength = 50 };
    private readonly TextBox matKhau = new() { Name = "MatKhau", UseSystemPasswordChar = true };
    private readonly ComboBox loaiNhanVien = new() { Name = "LoaiNhanVien", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label thongBao = Theme.Label("", 9, Theme.Pink);
    private readonly Button luu = Theme.Button("Lưu nhân viên");
    private readonly CancellationTokenSource huy = new();

    /// <summary>Nhận dữ liệu hiện tại hoặc null để cấp tài khoản mới.</summary>
    public FrmNhanVien(KhachQuanLyNhanVien ketNoi, PhanHoiNhanVien? thongTin)
    {
        khach = ketNoi;
        nhanVien = thongTin;
        Text = nhanVien is null ? "Thêm nhân viên" : "Cập nhật nhân viên";
        Font = Theme.Body;
        Load += (_, _) => Theme.DinhDangONhap(this);
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(550, nhanVien is null ? 650 : 550);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        var bang = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(24), AutoScroll = true };
        Controls.Add(bang);
        ThemTruong(bang, "Họ và tên *", hoTen);
        ThemTruong(bang, "Số điện thoại *", dienThoai);
        ThemTruong(bang, "Tên đăng nhập" + (nhanVien is null ? " *" : " (giữ nguyên)"), tenDangNhap);
        loaiNhanVien.Items.AddRange(["Nhân viên cửa hàng", "Người giao hàng"]);
        ThemTruong(bang, "Vai trò *", loaiNhanVien);
        if (nhanVien is null)
        {
            ThemTruong(bang, "Mật khẩu khởi tạo * (ít nhất 8 ký tự)", matKhau);
        }
        else
        {
            hoTen.Text = nhanVien.HoTen;
            dienThoai.Text = nhanVien.SoDienThoai;
            tenDangNhap.Text = nhanVien.TenDangNhap;
            tenDangNhap.ReadOnly = true;
        }

        loaiNhanVien.SelectedIndex = nhanVien?.LoaiNhanVien == "GIAO_HANG" ? 1 : 0;
        thongBao.Name = "ThongBaoNhanVien";
        thongBao.Dock = DockStyle.Fill;
        thongBao.Height = 75;
        bang.Controls.Add(thongBao);
        FlowLayoutPanel thaoTac = new() { Dock = DockStyle.Fill, Height = 48 };
        Button quayLai = Theme.Button("Quay lại", true);
        quayLai.DialogResult = DialogResult.Cancel;
        luu.Name = "LuuNhanVien";
        thaoTac.Controls.AddRange([luu, quayLai]);
        bang.Controls.Add(thaoTac);
        AcceptButton = luu;
        CancelButton = quayLai;
        luu.Click += async (_, _) => await LuuAsync();
        FormClosed += (_, _) =>
        {
            huy.Cancel();
            matKhau.Clear();
        };
    }

    /// <summary>Thêm nhãn và ô nhập theo chiều dọc, không dồn trường vào một hàng.</summary>
    private static void ThemTruong(TableLayoutPanel bang, string nhan, Control control)
    {
        Label tieuDe = Theme.Label(nhan, 9, Theme.Ink, true);
        tieuDe.Dock = DockStyle.Fill;
        bang.Controls.Add(tieuDe);
        control.Dock = DockStyle.Top;
        control.Margin = new Padding(0, 0, 0, 16);
        control.AccessibleName = nhan;
        bang.Controls.Add(control);
    }

    /// <summary>Kiểm tra bắt buộc, chặn gửi hai lần và chỉ đóng sau API thành công.</summary>
    private async Task LuuAsync()
    {
        if (!luu.Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(hoTen.Text) || string.IsNullOrWhiteSpace(dienThoai.Text)
            || string.IsNullOrWhiteSpace(tenDangNhap.Text) || nhanVien is null && matKhau.Text.Length < 8)
        {
            thongBao.Text = "Nhập đủ họ tên, điện thoại, tài khoản; mật khẩu mới tối thiểu 8 ký tự.";
            return;
        }

        luu.Enabled = false;
        thongBao.Text = "Đang lưu…";
        string loai = loaiNhanVien.SelectedIndex == 0 ? "CUA_HANG" : "GIAO_HANG";
        try
        {
            if (nhanVien is null)
            {
                await khach.TaoMoiAsync(new YeuCauTaoNhanVien
                {
                    HoTen = hoTen.Text.Trim(),
                    SoDienThoai = dienThoai.Text.Trim(),
                    LoaiNhanVien = loai,
                    TenDangNhap = tenDangNhap.Text.Trim(),
                    MatKhau = matKhau.Text
                }, huy.Token);
            }
            else
            {
                await khach.CapNhatAsync(nhanVien.MaNhanVien, new YeuCauCapNhatNhanVien
                {
                    HoTen = hoTen.Text.Trim(),
                    SoDienThoai = dienThoai.Text.Trim(),
                    LoaiNhanVien = loai,
                    TrangThaiTaiKhoan = nhanVien.TrangThaiTaiKhoan
                }, huy.Token);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi is OperationCanceledException ? "Kết nối quá hạn. Quay lại và tra cứu trước khi thử tiếp." : loi.Message;
            // Lỗi kết nối có thể xảy ra sau commit; không tự gửi lại thao tác tạo.
            if (loi is HttpRequestException { StatusCode: System.Net.HttpStatusCode.BadRequest or System.Net.HttpStatusCode.Conflict })
            {
                luu.Enabled = true;
            }
        }
    }
}
