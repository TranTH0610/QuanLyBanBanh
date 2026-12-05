using LoViSong.Contracts.Requests.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.Admin.UC11_QuanLyNhanVien;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.ApiClients.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC11_QuanLyNhanVien;

/// <summary>UC-11 trên Windows Forms, đọc/ghi nhân viên qua BackEnd API.</summary>
internal sealed class UcNhanVien : DesignPage
{
    private readonly KhachQuanLyNhanVien khach;
    private readonly CancellationTokenSource huy = new();
    private readonly DataGridView bang = Theme.Grid("Nhân viên", "Điện thoại", "Tên đăng nhập", "Vai trò", "Trạng thái");
    private readonly TextBox tuKhoa = Theme.Search("Tên, điện thoại hoặc tài khoản");
    private readonly Label thongBao = Theme.Label("", 9, Theme.Muted);
    private readonly Button traCuu = Theme.Button("Tra cứu", true);
    private readonly Button them = Theme.Button("+ Thêm nhân viên");
    private bool dangXuLy;

    /// <summary>Nhận phiên từ cửa sổ quản lý, không dùng DesignData.</summary>
    public UcNhanVien(PhanHoiDangNhap? phien = null)
        : base("Đội ngũ LÒ VI SÓNG", "Quản lý hồ sơ, vai trò và quyền truy cập của nhân viên.")
    {
        khach = new KhachQuanLyNhanVien(phien);
        Theme.ActionColumn(bang, "Cập nhật");
        Theme.ActionColumn(bang, "Khóa / Mở");
        Theme.PaintStatus(bang, 4);
        bang.Name = "DanhSachNhanVien";
        bang.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        bang.Columns[0].MinimumWidth = 150;
        bang.Columns[2].MinimumWidth = 145;
        bang.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        // Giữ nhãn vai trò trên một dòng, kể cả khi Windows phóng to chữ.
        bang.Columns[3].MinimumWidth = Math.Max(185,
            TextRenderer.MeasureText("Nhân viên cửa hàng", bang.Font).Width
            + bang.DefaultCellStyle.Padding.Horizontal + 12);
        bang.Columns[3].DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        tuKhoa.Name = "TuKhoaNhanVien";
        tuKhoa.MaxLength = 150;
        them.Width = 185;
        them.Name = "ThemNhanVien";
        traCuu.Name = "TraCuuNhanVien";
        thongBao.Name = "ThongBaoDanhSachNhanVien";
        thongBao.Dock = DockStyle.Fill;
        Body.Controls.Add(Theme.Vertical((Theme.Toolbar(tuKhoa, traCuu, them), 112),
            (thongBao, 50), (Theme.ListPanel(bang), -1)));
        Load += async (_, _) => await TaiAsync();
        traCuu.Click += async (_, _) => await TaiAsync();
        them.Click += async (_, _) => await MoHoSoAsync(null);
        bang.CellClick += async (_, suKien) =>
        {
            if (suKien.RowIndex < 0 || bang.Rows[suKien.RowIndex].Tag is not PhanHoiNhanVien nhanVien)
            {
                return;
            }

            if (suKien.ColumnIndex == 5)
            {
                await MoHoSoAsync(nhanVien.MaNhanVien);
            }
            else if (suKien.ColumnIndex == 6)
            {
                await DoiTrangThaiAsync(nhanVien.MaNhanVien);
            }
        };
    }

    /// <summary>Tải bảng thật, hiển thị rõ trạng thái đang tải/rỗng/lỗi.</summary>
    internal async Task TaiAsync()
    {
        traCuu.Enabled = false;
        bang.Rows.Clear();
        thongBao.Text = "Đang tải nhân viên…";
        try
        {
            var danhSach = await khach.LayDanhSachAsync(tuKhoa.Text.Trim(), huy.Token);
            foreach (var nhanVien in danhSach)
            {
                string vaiTro = nhanVien.VaiTro == "GIAO_HANG" ? "Người giao hàng" : "Nhân viên cửa hàng";
                string trangThai = nhanVien.TrangThaiTaiKhoan switch
                {
                    "ACTIVE" => "Hoạt động",
                    "LOCKED" => "Đã khóa",
                    _ => "Ngừng hoạt động"
                };
                int viTri = bang.Rows.Add(nhanVien.HoTen, nhanVien.SoDienThoai, nhanVien.TenDangNhap, vaiTro, trangThai);
                bang.Rows[viTri].Tag = nhanVien;
            }

            thongBao.Text = danhSach.Count == 0 ? "Không có nhân viên phù hợp." : $"{danhSach.Count} nhân viên";
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi is OperationCanceledException ? "Kết nối quá hạn. Bấm Tra cứu để thử lại." : loi.Message;
        }
        finally
        {
            if (!IsDisposed)
            {
                traCuu.Enabled = true;
            }
        }
    }

    /// <summary>Mở form tạo hoặc đọc lại hồ sơ trước khi sửa.</summary>
    private async Task MoHoSoAsync(int? maNhanVien)
    {
        if (dangXuLy)
        {
            return;
        }
        dangXuLy = true;
        try
        {
            var nhanVien = maNhanVien.HasValue ? await khach.XemChiTietAsync(maNhanVien.Value, huy.Token) : null;
            using FrmNhanVien hop = new(khach, nhanVien);
            hop.ShowDialog(this);
            await TaiAsync();
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi.Message;
        }
        finally
        {
            dangXuLy = false;
        }
    }

    /// <summary>Xác nhận khóa/mở; không xóa hồ sơ hoặc lịch sử.</summary>
    private async Task DoiTrangThaiAsync(int maNhanVien)
    {
        if (dangXuLy)
        {
            return;
        }
        dangXuLy = true;
        try
        {
            var nhanVien = await khach.XemChiTietAsync(maNhanVien, huy.Token);
            bool khoa = nhanVien.TrangThaiTaiKhoan == "ACTIVE";
            string thaoTac = khoa ? "Khóa" : "Mở";
            if (MessageBox.Show(this, thaoTac + " tài khoản " + nhanVien.TenDangNhap + "?",
                "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            await khach.CapNhatAsync(maNhanVien, new YeuCauCapNhatNhanVien
            {
                HoTen = nhanVien.HoTen,
                SoDienThoai = nhanVien.SoDienThoai,
                LoaiNhanVien = nhanVien.LoaiNhanVien,
                TrangThaiTaiKhoan = khoa ? "LOCKED" : "ACTIVE"
            }, huy.Token);
            await TaiAsync();
        }
        catch (OperationCanceledException) when (huy.IsCancellationRequested) { }
        catch (Exception loi)
        {
            thongBao.Text = loi.Message;
        }
        finally
        {
            dangXuLy = false;
        }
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
