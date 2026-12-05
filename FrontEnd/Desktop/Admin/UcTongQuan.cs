using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;
using LoViSong.Desktop.Admin.UC12_BaoCaoThongKe;
using LoViSong.Desktop.ApiClients.Admin.UC12_BaoCaoThongKe;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin;

/// <summary>Tổng quan dùng lại báo cáo UC-12, không đọc DesignData hoặc tự tính nghiệp vụ doanh thu.</summary>
internal sealed class UcTongQuan : DesignPage
{
    private readonly KhachBaoCao khachBaoCao;
    private readonly CancellationTokenSource huy = new();
    private readonly Button capNhat = Theme.Button("Cập nhật", true);
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private readonly Panel noiDung = new() { Dock = DockStyle.Fill };
    private bool daGiaiPhong;

    /// <summary>Nhận phiên Admin từ cửa sổ chính và mặc định xem 7 ngày gần nhất như báo cáo.</summary>
    public UcTongQuan(PhanHoiDangNhap? phien = null)
        : base("Tổng quan cửa hàng", "7 ngày gần nhất · Doanh thu và bánh bán theo ngày thu đủ COD.")
    {
        khachBaoCao = new KhachBaoCao(phien);
        capNhat.Name = "CapNhatTongQuan";
        thongBao.Name = "ThongBaoTongQuan";
        thongBao.Dock = DockStyle.Fill;
        noiDung.Name = "NoiDungTongQuan";
        noiDung.AutoScroll = true;
        var thanhCongCu = Theme.Toolbar(capNhat);
        thanhCongCu.Padding = Padding.Empty;
        Body.Controls.Add(Theme.Vertical((thanhCongCu, 64), (thongBao, 44), (noiDung, -1)));
        Load += async (_, _) => await TaiAsync();
        capNhat.Click += async (_, _) => await TaiAsync();
    }

    /// <summary>Tải báo cáo cả kỳ và từng ngày cho biểu đồ; lỗi bỏ kết quả cũ và cho phép thử lại.</summary>
    internal async Task TaiAsync()
    {
        if (!capNhat.Enabled || daGiaiPhong) return;
        capNhat.Enabled = false;
        XoaNoiDung();
        thongBao.Text = "Đang tải tổng quan…";
        DateTime denNgay = DateTime.Today;
        DateTime tuNgay = denNgay.AddDays(-6);
        try
        {
            var baoCao = await khachBaoCao.XemAsync(tuNgay, denNgay, huy.Token);
            // API hiện có giữ cùng quy tắc thu đủ COD cho biểu đồ và số tổng cả kỳ.
            var cacNgay = new List<(DateTime Ngay, decimal DoanhThu)>();
            for (int viTri = 0; viTri < 7; viTri++)
            {
                DateTime ngay = tuNgay.AddDays(viTri);
                var baoCaoNgay = await khachBaoCao.XemAsync(ngay, ngay, huy.Token);
                cacNgay.Add((ngay, baoCaoNgay.DoanhThuThucThu));
            }
            if (huy.IsCancellationRequested) return;
            HienThi(baoCao, cacNgay);
            thongBao.Text = $"Dữ liệu từ {tuNgay:dd/MM/yyyy} đến {denNgay:dd/MM/yyyy}";
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested)
        {
            // Trang đã đóng: không cập nhật control hoặc giữ số liệu cũ.
        }
        catch (Exception loi) when (loi is HttpRequestException or UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            if (!huy.IsCancellationRequested)
            {
                thongBao.Text = loi is OperationCanceledException ? "Yêu cầu quá hạn. Bấm Cập nhật để thử lại."
                    : loi.Message + " Bấm Cập nhật để thử lại.";
            }
        }
        finally
        {
            if (!daGiaiPhong) capNhat.Enabled = true;
        }
    }

    /// <summary>Dùng chung thẻ chỉ số với báo cáo, hiển thị biểu đồ và bảng từ phản hồi API.</summary>
    private void HienThi(PhanHoiBaoCao baoCao, List<(DateTime Ngay, decimal DoanhThu)> cacNgay)
    {
        var giua = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        giua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        giua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var bieuDo = TaoThe("Doanh thu COD · 7 ngày gần nhất", new BieuDoDoanhThu(cacNgay));
        bieuDo.Margin = new Padding(0, 0, 8, 0);
        var banChay = Theme.Grid("Bánh", "Đã bán", "Doanh số bánh");
        banChay.Name = "BanhBanChayTongQuan";
        banChay.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        // Tên dài dùng dấu rút gọn và tooltip, không ngắt đôi một từ tiếng Việt.
        banChay.Columns[0].MinimumWidth = 140;
        banChay.Columns[0].DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        banChay.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        banChay.Columns[1].Width = Math.Max(85, banChay.Columns[1].MinimumWidth);
        banChay.Columns[2].MinimumWidth = Math.Max(145, banChay.Columns[2].MinimumWidth);
        foreach (var banh in baoCao.BanhBanChay)
        {
            int viTri = banChay.Rows.Add(banh.TenBanh, banh.SoLuongDaBan, Theme.Tien(banh.DoanhSoBanh));
            banChay.Rows[viTri].Cells[0].ToolTipText = banh.TenBanh;
        }
        banChay.ClearSelection();
        var theBanChay = TaoThe(baoCao.BanhBanChay.Count == 0 ? "Chưa có dữ liệu bánh bán" : "Bánh bán chạy", banChay);
        theBanChay.Margin = new Padding(8, 0, 0, 0);
        giua.Controls.Add(bieuDo, 0, 0);
        giua.Controls.Add(theBanChay, 1, 0);
        var trangThai = Theme.Grid("Trạng thái đơn", "Số đơn trong kỳ");
        trangThai.Name = "TrangThaiDonTongQuan";
        trangThai.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        foreach (var muc in baoCao.DonTheoTrangThai)
        {
            trangThai.Rows.Add(UcBaoCao.NhanTrangThai(muc.Key), muc.Value);
        }
        trangThai.ClearSelection();
        // Giữ đủ chiều cao cho dữ liệu; cửa sổ thấp cuộn nội dung thay vì ép bảng còn mỗi tiêu đề.
        int chieuCaoTrangThai = trangThai.ColumnHeadersHeight
            + trangThai.Rows.Cast<DataGridViewRow>().Sum(dong => dong.Height) + 88;
        var boCuc = Theme.Vertical((UcBaoCao.TaoTongHop(baoCao), 150), (giua, 360),
            (TaoThe("Đơn hàng theo trạng thái", trangThai), chieuCaoTrangThai));
        boCuc.Dock = DockStyle.Top;
        boCuc.Height = 150 + 360 + chieuCaoTrangThai;
        bool? daXepDoc = null;

        /// <summary>Xếp biểu đồ và bảng thành hai hàng khi cửa sổ hẹp để giữ đủ chỗ cho chữ.</summary>
        void CanBoCucTongQuan()
        {
            bool xepDoc = giua.ClientSize.Width < 900;
            if (daXepDoc == xepDoc)
            {
                return;
            }

            daXepDoc = xepDoc;
            giua.SuspendLayout();
            giua.ColumnStyles.Clear();
            giua.RowStyles.Clear();
            if (xepDoc)
            {
                giua.SetCellPosition(theBanChay, new TableLayoutPanelCellPosition(0, 1));
                giua.ColumnCount = 1;
                giua.RowCount = 2;
                giua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                giua.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
                giua.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
                bieuDo.Margin = new Padding(0, 0, 0, 10);
                theBanChay.Margin = new Padding(0, 10, 0, 0);
            }
            else
            {
                giua.ColumnCount = 2;
                giua.SetCellPosition(theBanChay, new TableLayoutPanelCellPosition(1, 0));
                giua.RowCount = 1;
                giua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                giua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                giua.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                bieuDo.Margin = new Padding(0, 0, 8, 0);
                theBanChay.Margin = new Padding(8, 0, 0, 0);
            }

            int chieuCaoGiua = xepDoc ? 700 : 360;
            var bangBoCuc = boCuc.Controls.OfType<TableLayoutPanel>().Single();
            bangBoCuc.RowStyles[1].Height = chieuCaoGiua;
            boCuc.Height = 150 + chieuCaoGiua + chieuCaoTrangThai;
            giua.ResumeLayout(true);
        }

        giua.SizeChanged += (_, _) => CanBoCucTongQuan();
        noiDung.Controls.Add(boCuc);
        CanBoCucTongQuan();
    }

    /// <summary>Đặt tiêu đề và nội dung trong thẻ trắng, để chữ tự co theo chiều rộng thẻ.</summary>
    private static Control TaoThe(string tieuDe, Control noiDungThe)
    {
        var the = new RoundedPanel { Dock = DockStyle.Fill, Padding = new Padding(16) };
        var nhan = Theme.Label(tieuDe, 11, Theme.Ink, true);
        nhan.Dock = DockStyle.Top;
        nhan.Height = 36;
        noiDungThe.Dock = DockStyle.Fill;
        the.Controls.Add(noiDungThe);
        the.Controls.Add(nhan);
        return the;
    }

    /// <summary>Giải phóng kết quả trước khi tải lại để không hiện nhầm dữ liệu cũ.</summary>
    private void XoaNoiDung()
    {
        foreach (Control control in noiDung.Controls.Cast<Control>().ToArray())
        {
            noiDung.Controls.Remove(control);
            control.Dispose();
        }
    }

    /// <summary>Hủy các lần đọc đang chờ khi đổi trang, giải phóng client đúng một lần.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !daGiaiPhong)
        {
            daGiaiPhong = true;
            huy.Cancel();
            khachBaoCao.Dispose();
        }
        base.Dispose(disposing);
    }
}
