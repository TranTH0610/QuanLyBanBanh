using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;
using LoViSong.Desktop.ApiClients.Admin.UC15_QuanLyBanh;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC15_QuanLyBanh;

/// <summary>Danh sách API dùng chung cho quản lý thông tin bánh và tồn trên Windows Forms.</summary>
internal class UcQuanLyBanh : DesignPage
{
    private readonly KhachQuanLyBanh khachApi;
    private readonly CancellationTokenSource huy = new();
    private readonly DataGridView bang;
    private readonly TextBox tuKhoa = Theme.Search("Tìm bánh theo tên...");
    private readonly Button tim = Theme.Button("Tìm bánh", true);
    private readonly Button them = Theme.Button("+ Thêm bánh mới");
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private readonly bool xemTon;
    private bool dangXuLy;
    private bool daGiaiPhong;

    /// <summary>Nhận phiên thật; hai trang dùng chung tải/lỗi/mở form để tránh lặp xử lý.</summary>
    public UcQuanLyBanh(PhanHoiDangNhap? phien = null, bool trangTon = false)
        : base(trangTon ? "Tồn bánh thành phẩm" : "Những chiếc bánh của Lò",
            trangTon ? "Khả dụng = hiện có − đang giữ. Điều chỉnh cần lý do và được ghi nhật ký."
                : "Thêm, cập nhật thông tin hoặc tạm ngừng kinh doanh bánh.")
    {
        khachApi = new(phien);
        xemTon = trangTon;
        bang = xemTon ? Theme.Grid("Tên bánh", "Hiện có", "Đang giữ", "Khả dụng", "Tình trạng")
            : Theme.Grid("Tên bánh", "Đơn giá", "Khả dụng", "Trạng thái");
        bang.Name = "DanhSachBanh";
        bang.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        bang.Columns[0].MinimumWidth = 250;
        bang.Columns[0].FillWeight = 150;
        Theme.ActionColumn(bang, xemTon ? "Điều chỉnh" : "Cập nhật");
        Theme.PaintStatus(bang, xemTon ? 4 : 3);
        tuKhoa.Name = "TuKhoaBanh";
        tuKhoa.MaxLength = 150;
        tuKhoa.Width = 330;
        tim.Name = "TimBanh";
        them.Name = "ThemBanh";
        them.Width = 180;
        thongBao.Name = "ThongBaoDanhSachBanh";
        thongBao.Dock = DockStyle.Fill;
        var thanhCongCu = xemTon ? Theme.Toolbar(tuKhoa, tim) : Theme.Toolbar(tuKhoa, tim, them);
        Body.Controls.Add(Theme.Vertical((thanhCongCu, 112), (thongBao, 52), (Theme.ListPanel(bang), -1)));
        Load += async (_, _) => await TaiAsync();
        tim.Click += async (_, _) => await TaiAsync();
        them.Click += async (_, _) => await MoFormAsync(null);
        tuKhoa.KeyDown += async (_, suKien) =>
        {
            if (suKien.KeyCode == Keys.Enter)
            {
                suKien.SuppressKeyPress = true;
                await TaiAsync();
            }
        };
        bang.CellClick += async (_, suKien) =>
        {
            if (suKien.RowIndex < 0 || suKien.ColumnIndex != bang.Columns.Count - 1
                || bang.Rows[suKien.RowIndex].Tag is not PhanHoiQuanLyBanh banh) return;
            await MoFormAsync(banh.MaBanh);
        };
    }

    /// <summary>Tải danh sách thật; bỏ bảng cũ khi lỗi để tránh dùng số tồn chưa kiểm chứng.</summary>
    internal async Task TaiAsync()
    {
        if (dangXuLy || IsDisposed) return;
        dangXuLy = true;
        tim.Enabled = false;
        them.Enabled = false;
        bang.Rows.Clear();
        thongBao.Text = "Đang tải dữ liệu bánh…";
        try
        {
            var ketQua = await khachApi.TraCuuAsync(tuKhoa.Text.Trim(), null, huy.Token);
            if (huy.IsCancellationRequested) return;
            foreach (var banh in ketQua.CacBanh)
            {
                string trangThai = banh.TrangThaiBan switch
                {
                    "TAM_NGUNG" => "Tạm ngừng", "HET_HANG" => "Hết hàng", _ => "Đang bán"
                };
                int viTri = xemTon ? bang.Rows.Add(banh.TenBanh, banh.SoLuongHienCo, banh.SoLuongDangGiu,
                    banh.SoLuongKhaDung, string.IsNullOrEmpty(banh.CanhBao) ? "Còn bánh" : banh.CanhBao)
                    : bang.Rows.Add(banh.TenBanh, Theme.Tien(banh.DonGiaHienHanh), banh.SoLuongKhaDung, trangThai);
                bang.Rows[viTri].Tag = banh;
                bang.Rows[viTri].Cells[0].ToolTipText = $"#{banh.MaBanh} · {banh.TenBanh}";
            }
            bang.ClearSelection();
            thongBao.Text = ketQua.CacBanh.Count == 0 ? "Không tìm thấy bánh phù hợp."
                : $"{ketQua.CacBanh.Count} loại bánh · Dữ liệu từ BackEnd API";
        }
        catch (Exception loi) when (loi is HttpRequestException or UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            if (!huy.IsCancellationRequested) thongBao.Text = loi is OperationCanceledException
                ? "Yêu cầu quá hạn. Bấm Tìm bánh để thử lại." : loi.Message + " Bấm Tìm bánh để thử lại.";
        }
        finally
        {
            dangXuLy = false;
            if (!IsDisposed)
            {
                tim.Enabled = true;
                them.Enabled = true;
            }
        }
    }

    /// <summary>Đọc lại bánh trước khi sửa; đóng form thì tải trạng thái thật, không tự gửi lại thao tác ghi.</summary>
    private async Task MoFormAsync(int? maBanh)
    {
        if (dangXuLy) return;
        dangXuLy = true;
        try
        {
            var ketQua = await khachApi.TraCuuAsync("", maBanh, huy.Token);
            if (huy.IsCancellationRequested) return;
            var banh = maBanh.HasValue ? ketQua.CacBanh.Single() : null;
            if (xemTon && banh?.SoLuongHienCo is null) throw new InvalidOperationException("Chưa có dữ liệu tồn, không thể điều chỉnh.");
            using var form = new FrmBanh(khachApi, banh, ketQua.CacDanhMuc, xemTon);
            form.ShowDialog(this);
        }
        catch (Exception loi) when (loi is HttpRequestException or UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            if (!huy.IsCancellationRequested) thongBao.Text = loi is OperationCanceledException ? "Yêu cầu quá hạn." : loi.Message;
        }
        finally
        {
            dangXuLy = false;
        }
        if (!huy.IsCancellationRequested) await TaiAsync();
    }

    /// <summary>Hủy yêu cầu và giải phóng client đúng một lần khi rời trang.</summary>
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
