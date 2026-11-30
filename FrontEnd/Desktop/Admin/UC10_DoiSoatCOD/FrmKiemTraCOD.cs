using LoViSong.Contracts.Requests.Admin.UC10_DoiSoatCOD;
using LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;
using LoViSong.Desktop.ApiClients.Admin.UC10_DoiSoatCOD;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC10_DoiSoatCOD;

/// <summary>UC-10.3: kiểm tra kết quả; số tiền luôn chỉ đọc.</summary>
internal sealed class FrmKiemTraCOD : Form
{
    private readonly KhachDoiSoatCOD khach;
    private readonly PhanHoiKhoanCOD khoan;
    private readonly ComboBox ketQua = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox huongXuLy = new() { Dock = DockStyle.Top, Multiline = true, Height = 85, MaxLength = 255 };
    private readonly Label thongBao = Theme.Label("", 9, Theme.Pink);
    private readonly Button luu = Theme.Button("Lưu kiểm tra");
    private readonly CancellationTokenSource huy = new();

    /// <summary>Hiển thị tiền và lịch sử; chỉ cho sửa kết quả/hướng xử lý.</summary>
    public FrmKiemTraCOD(KhachDoiSoatCOD ketNoi, PhanHoiKhoanCOD thongTin)
    {
        khach = ketNoi;
        khoan = thongTin;
        Text = "Kiểm tra COD · " + khoan.MaDon;
        Font = Theme.Body;
        Load += (_, _) => Theme.DinhDangONhap(this);
        BackColor = Theme.Background;
        ClientSize = new Size(640, 710);
        StartPosition = FormStartPosition.CenterParent;
        AutoScroll = true;
        var noiDung = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(24) };
        Controls.Add(noiDung);
        string tomTat = "COD đã thu: " + UcDoiSoat.Tien(khoan.SoTienDaThu)
            + "\nBàn giao: " + UcDoiSoat.Tien(khoan.SoTienBanGiao)
            + "\nChênh lệch: " + UcDoiSoat.Tien(khoan.ChenhLech)
            + "\nNgười nhận: " + (khoan.NguoiNhanBanGiao ?? "Chưa bàn giao")
            + "\nLần nhận: " + khoan.ThoiDiemBanGiao?.ToLocalTime().ToString("g");
        Label thongTinTien = Theme.Label(tomTat);
        thongTinTien.Height = 150;
        Them(noiDung, thongTinTien);
        Them(noiDung, Theme.Label("Kết quả kiểm tra", 10, null, true));
        string thucTe = khoan.ChenhLech < 0 ? "THIEU_TIEN" : khoan.ChenhLech > 0 ? "THUA_TIEN" : "DU_TIEN";
        ketQua.Items.AddRange([UcDoiSoat.NhanKetQua(thucTe), "Đang xử lý"]);
        ketQua.SelectedIndex = khoan.KetQuaDoiSoat == "DANG_XU_LY" ? 1 : 0;
        Them(noiDung, ketQua);
        Them(noiDung, Theme.Label("Hướng xử lý / ghi chú", 10, null, true));
        huongXuLy.Text = khoan.HuongXuLy ?? "";
        Them(noiDung, huongXuLy);
        Them(noiDung, Theme.Label("Lịch sử kiểm tra", 10, null, true));
        TextBox lichSu = new() { Multiline = true, ReadOnly = true, Height = 120, Dock = DockStyle.Top, ScrollBars = ScrollBars.Vertical };
        lichSu.Text = string.Join(Environment.NewLine, khoan.LichSu.Select(dong =>
            $"{dong.ThoiDiem.ToLocalTime():g} · {dong.NguoiKiemTra} · {UcDoiSoat.NhanKetQua(dong.KetQua)} · {dong.HuongXuLy}"));
        Them(noiDung, lichSu);
        thongBao.Height = 60;
        Them(noiDung, thongBao);
        Them(noiDung, luu);
        luu.Enabled = khoan.SoTienBanGiao.HasValue;
        ketQua.Enabled = luu.Enabled;
        huongXuLy.ReadOnly = !luu.Enabled;
        if (!luu.Enabled) thongBao.Text = "Nhân viên chưa ghi nhận tiền bàn giao.";
        luu.Click += async (_, _) => await LuuAsync(thucTe);
        FormClosed += (_, _) => huy.Cancel();
    }

    /// <summary>Thêm control theo chiều dọc, giữ khoảng cách và chiều rộng.</summary>
    private static void Them(TableLayoutPanel bang, Control control)
    {
        control.Width = 570;
        control.Margin = new Padding(0, 0, 0, 12);
        bang.Controls.Add(control);
    }

    /// <summary>Chặn gửi lặp; lỗi xung đột/kết nối yêu cầu tải lại trước khi gửi tiếp.</summary>
    private async Task LuuAsync(string thucTe)
    {
        if (!luu.Enabled) return;
        if ((khoan.ChenhLech != 0 || ketQua.SelectedIndex == 1) && string.IsNullOrWhiteSpace(huongXuLy.Text))
        {
            thongBao.Text = "Cần nhập hướng xử lý cho khoản chênh lệch hoặc đang xử lý.";
            return;
        }

        luu.Enabled = false;
        try
        {
            await khach.LuuAsync(khoan.MaPhieuThu, new YeuCauKiemTraCOD
            {
                KetQua = ketQua.SelectedIndex == 1 ? "DANG_XU_LY" : thucTe,
                HuongXuLy = huongXuLy.Text.Trim(),
                ThoiDiemDaDoc = khoan.ThoiDiemCapNhat
            }, huy.Token);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi.Message + " Đóng hộp thoại để tải lại dữ liệu.";
            if (loi is HttpRequestException { StatusCode: System.Net.HttpStatusCode.BadRequest }) luu.Enabled = true;
        }
    }
}
