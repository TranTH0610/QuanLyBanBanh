using System.Globalization;
using LoViSong.Contracts.Responses.Admin.UC12_BaoCaoThongKe;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.ApiClients.Admin.UC12_BaoCaoThongKe;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC12_BaoCaoThongKe;

/// <summary>UC-12: báo cáo chỉ đọc bằng dữ liệu thật, giữ giao diện native Windows Forms.</summary>
internal sealed class UcBaoCao : DesignPage
{
    private readonly KhachBaoCao khach;
    private readonly CancellationTokenSource huy = new();
    private readonly DateTimePicker tuNgay = new()
    {
        Name = "ReportFrom", Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
        Value = DateTime.Today.AddDays(-6), AccessibleName = "Từ ngày"
    };
    private readonly DateTimePicker denNgay = new()
    {
        Name = "ReportTo", Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
        Value = DateTime.Today, AccessibleName = "Đến ngày"
    };
    private readonly Button xem = Theme.Button("Xem báo cáo");
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private readonly Panel noiDung = new() { Dock = DockStyle.Fill };

    /// <summary>Nhận phiên Admin và tải dữ liệu khi trang được mở.</summary>
    public UcBaoCao(PhanHoiDangNhap? phien = null)
        : base("Báo cáo kinh doanh", "Số đơn theo ngày tạo · Doanh thu và bánh bán theo ngày thu đủ COD.")
    {
        khach = new KhachBaoCao(phien);
        FlowLayoutPanel boLoc = new() { Dock = DockStyle.Fill, WrapContents = false };
        boLoc.Controls.Add(TruongNgay("Từ ngày", tuNgay));
        boLoc.Controls.Add(TruongNgay("Đến ngày", denNgay));
        xem.Name = "ApplyReportFilter";
        xem.Margin = new Padding(8, 28, 0, 0);
        boLoc.Controls.Add(xem);
        thongBao.Name = "ThongBaoBaoCao";
        thongBao.Dock = DockStyle.Fill;
        Body.Controls.Add(Theme.Vertical((boLoc, 110), (thongBao, 50), (noiDung, -1)));
        xem.Click += async (_, _) => await TaiAsync();
        Load += async (_, _) => await TaiAsync();
    }

    /// <summary>Kiểm tra khoảng ngày, tải thật và xóa số liệu cũ nếu yêu cầu thất bại.</summary>
    internal async Task TaiAsync()
    {
        if (!xem.Enabled)
        {
            return;
        }

        XoaNoiDung();
        if (tuNgay.Value.Date > denNgay.Value.Date)
        {
            thongBao.Text = "Ngày bắt đầu không được sau ngày kết thúc.";
            return;
        }

        xem.Enabled = false;
        tuNgay.Enabled = false;
        denNgay.Enabled = false;
        thongBao.Text = "Đang tải báo cáo…";
        try
        {
            PhanHoiBaoCao ketQua = await khach.XemAsync(tuNgay.Value, denNgay.Value, huy.Token);
            HienThi(ketQua);
            thongBao.Text = "Dữ liệu từ " + tuNgay.Value.ToString("dd/MM/yyyy") + " đến " + denNgay.Value.ToString("dd/MM/yyyy");
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi is OperationCanceledException ? "Kết nối quá hạn. Bấm Xem báo cáo để thử lại." : loi.Message;
        }
        finally
        {
            if (!IsDisposed)
            {
                xem.Enabled = true;
                tuNgay.Enabled = true;
                denNgay.Enabled = true;
            }
        }
    }

    /// <summary>Hiển thị số tổng, đủ tám trạng thái và bảng xếp hạng.</summary>
    private void HienThi(PhanHoiBaoCao ketQua)
    {
        var tongHop = TaoTongHop(ketQua);
        var trangThai = Theme.Grid("Trạng thái", "Số đơn");
        trangThai.Name = "OrderStatusGrid";
        trangThai.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        trangThai.Columns[1].Width = 80;
        trangThai.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
        foreach (var muc in ketQua.DonTheoTrangThai)
        {
            trangThai.Rows.Add(NhanTrangThai(muc.Key), muc.Value);
        }
        trangThai.ClearSelection();
        trangThai.SizeChanged += (_, _) => CanHangTrangThai(trangThai);

        var banChay = Theme.Grid("Bánh", "Đã bán", "Doanh số bánh");
        banChay.Name = "BestSellerGrid";
        banChay.Columns[0].MinimumWidth = 150;
        banChay.Columns[1].MinimumWidth = Math.Max(80, banChay.Columns[1].MinimumWidth);
        banChay.Columns[2].MinimumWidth = Math.Max(160, banChay.Columns[2].MinimumWidth);
        banChay.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        foreach (var banh in ketQua.BanhBanChay)
        {
            int viTri = banChay.Rows.Add(banh.TenBanh, banh.SoLuongDaBan, Tien(banh.DoanhSoBanh));
            banChay.Rows[viTri].Cells[0].ToolTipText = banh.TenBanh;
        }
        banChay.ClearSelection();
        var haiBang = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        haiBang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        haiBang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        var cotTrai = TheBaoCao("Đơn hàng theo trạng thái", trangThai);
        var cotPhai = TheBaoCao(ketQua.BanhBanChay.Count == 0 ? "Chưa có dữ liệu bánh bán" : "Bánh bán chạy", banChay);
        cotTrai.Margin = new Padding(0, 0, 8, 0);
        cotPhai.Margin = new Padding(8, 0, 0, 0);
        haiBang.Controls.Add(cotTrai, 0, 0);
        haiBang.Controls.Add(cotPhai, 1, 0);
        noiDung.Controls.Add(Theme.Vertical((tongHop, 150), (haiBang, -1)));
    }

    /// <summary>Dùng chung bốn chỉ số với Tổng quan để cùng số liệu, nhãn và định dạng.</summary>
    internal static Control TaoTongHop(PhanHoiBaoCao ketQua)
    {
        var tongHop = Theme.Stats(
            ("Doanh thu thực thu", Tien(ketQua.DoanhThuThucThu), "Theo thời điểm thu đủ COD"),
            ("Đơn tạo trong kỳ", ketQua.TongDonTaoTrongKy.ToString(), "Theo ngày tạo đơn"),
            ("Đơn đã thu COD", ketQua.SoDonDaThuCOD.ToString(), "Mỗi đơn được tính một lần"),
            ("Bánh đã bán", ketQua.TongSoBanhDaBan.ToString(), "Theo ngày thu đủ COD"));
        tongHop.Name = "ChiSoBaoCao";
        return tongHop;
    }

    /// <summary>Định dạng tiền có phần lẻ để không mất độ chính xác doanh thu.</summary>
    private static string Tien(decimal soTien)
    {
        return Theme.Tien(soTien);
    }

    /// <summary>Đổi mã trạng thái đơn sang nhãn tiếng Việt.</summary>
    internal static string NhanTrangThai(string trangThai)
    {
        return trangThai switch
        {
            "CHO_XAC_NHAN" => "Chờ xác nhận", "DA_XAC_NHAN" => "Đã xác nhận", "DANG_LAM" => "Đang chuẩn bị",
            "DANG_GIAO" => "Đang giao", "GIAO_THAT_BAI" => "Giao thất bại", "HOAN_THANH" => "Hoàn thành",
            "DA_HUY" => "Đã hủy", "TU_CHOI" => "Đã từ chối", _ => trangThai
        };
    }

    /// <summary>Bố trí nhãn trên ô chọn ngày để không cắt chữ.</summary>
    private static Panel TruongNgay(string nhan, DateTimePicker oNgay)
    {
        Panel truong = Theme.TruongLoc(nhan, oNgay, 180);
        truong.Margin = new Padding(0, 0, 16, 0);
        return truong;
    }

    /// <summary>Giữ tiêu đề và bảng trong thẻ trắng.</summary>
    private static Control TheBaoCao(string tieuDe, DataGridView bang)
    {
        RoundedPanel the = new() { Dock = DockStyle.Fill, Padding = new Padding(16) };
        Label nhan = Theme.Label(tieuDe, 11, Theme.Ink, true);
        nhan.Dock = DockStyle.Top;
        nhan.Height = 38;
        the.Controls.Add(bang);
        the.Controls.Add(nhan);
        return the;
    }

    /// <summary>Co chiều cao tám trạng thái theo phần bảng còn trống.</summary>
    private static void CanHangTrangThai(DataGridView bang)
    {
        if (bang.Rows.Count == 0)
        {
            return;
        }
        int chieuCao = Math.Clamp((bang.ClientSize.Height - bang.ColumnHeadersHeight - 3) / bang.Rows.Count, 28, 42);
        foreach (DataGridViewRow hang in bang.Rows)
        {
            hang.Height = chieuCao;
        }
    }

    /// <summary>Giải phóng các control của kết quả trước khi tải kỳ khác.</summary>
    private void XoaNoiDung()
    {
        foreach (Control control in noiDung.Controls.Cast<Control>().ToArray())
        {
            noiDung.Controls.Remove(control);
            control.Dispose();
        }
    }

    /// <summary>Hủy yêu cầu khi rời trang báo cáo.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            huy.Cancel();
            khach.Dispose();
        }
        base.Dispose(disposing);
    }
}
