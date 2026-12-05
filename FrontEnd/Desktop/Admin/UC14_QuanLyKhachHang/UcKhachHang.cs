using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Desktop.ApiClients.Admin.UC14_QuanLyKhachHang;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;

/// <summary>Admin tra cứu, xem lịch sử và khóa/mở khách qua API thật.</summary>
internal sealed class UcKhachHang : DesignPage
{
    private readonly KhachQuanLyKhachHang khachApi;
    private readonly CancellationTokenSource huy = new();
    private readonly DataGridView bang = Theme.Grid("Khách hàng", "Liên hệ", "Số đơn", "Trạng thái");
    private readonly TextBox tuKhoa = Theme.Search("Họ tên, số điện thoại hoặc mã khách");
    private readonly ComboBox locTrangThai = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 165 };
    private readonly Button timKhach = Theme.Button("Tìm khách", true);
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private List<PhanHoiKhachHang> cacKhach = new();
    private bool dangXuLy;
    private bool daGiaiPhong;

    /// <summary>Nhận phiên Admin từ cửa sổ chính; giữ bảng liên hệ rõ ràng.</summary>
    public UcKhachHang(PhanHoiDangNhap? phien = null)
        : base("Khách hàng của Lò", "Tra cứu hồ sơ, lịch sử đặt bánh và khóa hoặc mở tài khoản.")
    {
        khachApi = new KhachQuanLyKhachHang(phien);
        bang.Name = "CustomerGrid";
        tuKhoa.Name = "CustomerSearch";
        tuKhoa.MaxLength = 150;
        tuKhoa.Width = 320;
        locTrangThai.Name = "CustomerStatusFilter";
        locTrangThai.AccessibleName = "Lọc trạng thái khách hàng";
        locTrangThai.Font = Theme.Body;
        locTrangThai.Items.AddRange(["Tất cả trạng thái", "Hoạt động", "Đã khóa", "Chưa hoạt động"]);
        // Chừa đủ khoảng đệm khung nhập và nút xổ xuống, không cắt nhãn đã chọn.
        int chieuRongNhan = locTrangThai.Items.Cast<string>()
            .Max(nhan => TextRenderer.MeasureText(nhan, locTrangThai.Font).Width);
        locTrangThai.Width = Math.Max(210, chieuRongNhan + 24 + SystemInformation.VerticalScrollBarWidth + 12);
        locTrangThai.DropDownWidth = locTrangThai.Width;
        locTrangThai.SelectedIndex = 0;
        timKhach.Name = "TimKhachHang";
        timKhach.Width = 120;
        Theme.ActionColumn(bang, "Xem hồ sơ");
        Theme.ActionColumn(bang, "Khóa / Mở");
        Theme.PaintStatus(bang, 3);
        bang.Columns[0].MinimumWidth = 200;
        bang.Columns[1].MinimumWidth = 240;
        bang.Columns[1].FillWeight = 150;
        bang.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        bang.Columns[2].Width = 80;
        bang.Columns[3].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        bang.Columns[3].Width = 125;
        bang.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        bang.DefaultCellStyle.Padding = new Padding(12, 10, 12, 10);
        thongBao.Name = "ThongBaoKhachHang";
        thongBao.Dock = DockStyle.Fill;
        Body.Controls.Add(Theme.Vertical((Theme.Toolbar(tuKhoa, locTrangThai, timKhach), 112),
            (thongBao, 52), (Theme.ListPanel(bang), -1)));
        Load += async (_, _) => await TaiAsync();
        timKhach.Click += async (_, _) => await TaiAsync();
        tuKhoa.KeyDown += async (_, suKien) =>
        {
            if (suKien.KeyCode == Keys.Enter)
            {
                suKien.SuppressKeyPress = true;
                await TaiAsync();
            }
        };
        locTrangThai.SelectedIndexChanged += (_, _) => HienThiDanhSach();
        bang.CellClick += async (_, suKien) =>
        {
            if (dangXuLy || suKien.RowIndex < 0 || suKien.ColumnIndex < 4
                || bang.Rows[suKien.RowIndex].Tag is not PhanHoiKhachHang khach)
            {
                return;
            }

            await MoHoSoAsync(khach.MaKhachHang, suKien.ColumnIndex == 5);
        };
    }

    /// <summary>Tải danh sách theo từ khóa; lỗi xóa bảng cũ và cho phép thử lại.</summary>
    internal async Task TaiAsync()
    {
        if (dangXuLy || IsDisposed) return;
        dangXuLy = true;
        timKhach.Enabled = false;
        cacKhach.Clear();
        bang.Rows.Clear();
        thongBao.Text = "Đang tải khách hàng…";
        try
        {
            var ketQua = await khachApi.TimKiemAsync(tuKhoa.Text.Trim(), huy.Token);
            if (huy.IsCancellationRequested) return;
            cacKhach = ketQua;
            HienThiDanhSach();
        }
        catch (Exception loi) when (loi is HttpRequestException or UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            if (!huy.IsCancellationRequested)
            {
                thongBao.Text = loi is OperationCanceledException ? "Yêu cầu quá hạn. Bấm Tìm khách để thử lại."
                    : loi.Message + " Bấm Tìm khách để thử lại.";
            }
        }
        finally
        {
            dangXuLy = false;
            if (!IsDisposed) timKhach.Enabled = true;
        }
    }

    /// <summary>Lọc trạng thái trên kết quả thật đã tải, không phát sinh thay đổi dữ liệu.</summary>
    private void HienThiDanhSach()
    {
        bang.Rows.Clear();
        foreach (var khach in cacKhach)
        {
            string trangThai = TenTrangThai(khach);
            if (locTrangThai.SelectedIndex > 0 && trangThai != locTrangThai.Text) continue;
            string lienHe = khach.SoDienThoai + Environment.NewLine + (khach.Email ?? "Chưa có email");
            int viTri = bang.Rows.Add(khach.HoTen + Environment.NewLine + "KH" + khach.MaKhachHang,
                lienHe, khach.SoDon, trangThai);
            bang.Rows[viTri].Tag = khach;
            bang.Rows[viTri].Cells[0].ToolTipText = khach.HoTen;
            bang.Rows[viTri].Cells[1].ToolTipText = lienHe;
        }
        bang.ClearSelection();
        thongBao.Text = bang.Rows.Count == 0 ? "Không tìm thấy khách hàng phù hợp."
            : $"{bang.Rows.Count} khách hàng phù hợp · Dữ liệu từ BackEnd API";
    }

    /// <summary>Phân biệt tài khoản hoạt động, khóa và chưa hoạt động.</summary>
    private static string TenTrangThai(PhanHoiKhachHang khach)
    {
        if (khach.TrangThaiTaiKhoan == "ACTIVE" && khach.TrangThaiHoSo == "NORMAL") return "Hoạt động";
        return khach.TrangThaiTaiKhoan == "INACTIVE" ? "Chưa hoạt động" : "Đã khóa";
    }

    /// <summary>Đọc lại hồ sơ trước khi xem hoặc xác nhận khóa/mở; đóng hộp thoại thì tải lại.</summary>
    internal async Task MoHoSoAsync(int maKhachHang, bool doiTrangThai)
    {
        if (dangXuLy) return;
        dangXuLy = true;
        timKhach.Enabled = false;
        try
        {
            var hoSo = await khachApi.XemHoSoAsync(maKhachHang, huy.Token);
            if (huy.IsCancellationRequested) return;
            using Form hopThoai = doiTrangThai ? new FrmKhoaMoKhachHang(khachApi, hoSo.KhachHang) : new FrmHoSoKhachHang(hoSo);
            hopThoai.ShowDialog(this);
        }
        catch (Exception loi) when (loi is HttpRequestException or UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            if (!huy.IsCancellationRequested) thongBao.Text = loi is OperationCanceledException ? "Yêu cầu quá hạn. Vui lòng thử lại." : loi.Message;
        }
        finally
        {
            dangXuLy = false;
            if (!IsDisposed) timKhach.Enabled = true;
        }

        if (doiTrangThai && !huy.IsCancellationRequested) await TaiAsync();
    }

    /// <summary>Hủy yêu cầu khi rời màn hình để phản hồi cũ không cập nhật trang mới.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !daGiaiPhong)
        {
            daGiaiPhong = true;
            huy.Cancel();
            khachApi.Dispose();
            huy.Dispose();
        }
        base.Dispose(disposing);
    }
}
