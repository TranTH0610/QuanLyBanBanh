using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC10_DoiSoatCOD;
using LoViSong.Desktop.ApiClients.Admin.UC10_DoiSoatCOD;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC10_DoiSoatCOD;

/// <summary>UC-10.1: tra cứu COD thật và mở kiểm tra trên Windows Forms.</summary>
internal sealed class UcDoiSoat : DesignPage
{
    private readonly KhachDoiSoatCOD khach;
    private readonly CancellationTokenSource huy = new();
    private readonly DataGridView bang = Theme.Grid("Mã đơn", "Người giao", "COD đã thu", "Đã bàn giao", "Chênh lệch", "Kết quả");
    private readonly DateTimePicker tuNgay = new() { Width = 130, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-30) };
    private readonly DateTimePicker denNgay = new() { Width = 130, Format = DateTimePickerFormat.Short };
    private readonly TextBox tuKhoa = Theme.Search("Mã đơn hoặc người giao");
    private readonly ComboBox boLoc = new() { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private readonly Button traCuu = Theme.Button("Tra cứu");

    /// <summary>Nhận phiên Admin từ đăng nhập, không dùng dữ liệu mẫu.</summary>
    public UcDoiSoat(PhanHoiDangNhap? phien = null)
        : base("Đối soát tiền COD", "Kiểm tra bàn giao và lưu hướng xử lý chênh lệch.")
    {
        khach = new KhachDoiSoatCOD(phien);
        boLoc.Items.AddRange(["Tất cả", "Chưa bàn giao", "Có chênh lệch", "Đã bàn giao"]);
        boLoc.SelectedIndex = 0;
        tuKhoa.Width = 260;
        Theme.ActionColumn(bang, "Kiểm tra");
        Theme.PaintStatus(bang, 5);
        bang.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        bang.Columns[0].MinimumWidth = 110;
        bang.Columns[1].MinimumWidth = 145;
        for (int cot = 2; cot <= 5; cot++) bang.Columns[cot].MinimumWidth = 140;
        bang.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        tuNgay.Format = DateTimePickerFormat.Custom;
        tuNgay.CustomFormat = "dd/MM/yyyy";
        denNgay.Format = DateTimePickerFormat.Custom;
        denNgay.CustomFormat = "dd/MM/yyyy";
        FlowLayoutPanel loc = new()
        {
            Dock = DockStyle.Fill, WrapContents = true, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Theme.Background
        };
        loc.Controls.AddRange([
            Theme.TruongLoc("Từ ngày", tuNgay, 145),
            Theme.TruongLoc("Đến ngày", denNgay, 145),
            Theme.TruongLoc("Tìm khoản COD", tuKhoa, 230),
            Theme.TruongLoc("Tình trạng bàn giao", boLoc, 175), traCuu
        ]);
        foreach (Control truong in loc.Controls) truong.Margin = new Padding(0, 0, 12, 12);
        traCuu.Width = 140;
        traCuu.Margin = new Padding(0, 28, 0, 12);
        thongBao.Dock = DockStyle.Fill;
        Body.Controls.Add(Theme.Vertical((loc, 0), (thongBao, 48), (Theme.ListPanel(bang), -1)));
        traCuu.Click += async (_, _) => await TaiAsync();
        Load += async (_, _) => await TaiAsync();
        bang.CellClick += async (_, suKien) =>
        {
            if (suKien.RowIndex >= 0 && suKien.ColumnIndex == 6
                && bang.Rows[suKien.RowIndex].Tag is PhanHoiKhoanCOD khoan)
            {
                await MoKiemTraAsync(khoan.MaPhieuThu);
            }
        };
    }

    /// <summary>Tải danh sách, xóa dữ liệu cũ khi lỗi để tránh hiểu nhầm.</summary>
    internal async Task TaiAsync()
    {
        traCuu.Enabled = false;
        bang.Rows.Clear();
        thongBao.Text = "Đang tải khoản COD…";
        try
        {
            string[] trangThai = ["all", "pending", "difference", "received"];
            var danhSach = await khach.TraCuuAsync(tuNgay.Value, denNgay.Value, tuKhoa.Text.Trim(), trangThai[boLoc.SelectedIndex], huy.Token);
            foreach (var khoan in danhSach)
            {
                int viTri = bang.Rows.Add(khoan.MaDon, khoan.NguoiGiao, Tien(khoan.SoTienDaThu),
                    Tien(khoan.SoTienBanGiao), khoan.ChenhLech.HasValue ? Tien(khoan.ChenhLech) : "—", NhanKetQua(khoan.KetQuaDoiSoat));
                bang.Rows[viTri].Tag = khoan;
            }

            thongBao.Text = danhSach.Count == 0 ? "Không có khoản COD phù hợp." : $"{danhSach.Count} khoản COD";
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi is OperationCanceledException ? "Kết nối quá hạn. Bấm Tra cứu để thử lại." : loi.Message;
        }
        finally
        {
            if (!IsDisposed) traCuu.Enabled = true;
        }
    }

    /// <summary>Đọc mới trước khi kiểm tra; tải lại sau khi đóng hộp thoại.</summary>
    private async Task MoKiemTraAsync(int maPhieu)
    {
        bang.Enabled = false;
        try
        {
            var khoan = await khach.XemChiTietAsync(maPhieu, huy.Token);
            using FrmKiemTraCOD hopThoai = new(khach, khoan);
            hopThoai.ShowDialog(this);
            await TaiAsync();
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi) { thongBao.Text = loi.Message; }
        finally { if (!IsDisposed) bang.Enabled = true; }
    }

    /// <summary>Định dạng tiền, giữ hai chữ số lẻ nếu có.</summary>
    internal static string Tien(decimal? soTien)
    {
        if (!soTien.HasValue) return "Chưa bàn giao";
        return Theme.Tien(soTien.Value);
    }

    /// <summary>Đổi mã kết quả thành nhãn tiếng Việt.</summary>
    internal static string NhanKetQua(string? ketQua)
    {
        return ketQua switch
        {
            "DU_TIEN" => "Đủ tiền",
            "THIEU_TIEN" => "Thiếu tiền",
            "THUA_TIEN" => "Thừa tiền",
            "DANG_XU_LY" => "Đang xử lý",
            _ => "Chưa bàn giao"
        };
    }

    /// <summary>Hủy yêu cầu khi rời màn hình.</summary>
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
