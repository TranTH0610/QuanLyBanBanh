using LoViSong.Contracts.Responses.DungChung.UC14_QuanLyKhachHang;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;

/// <summary>Hồ sơ liên hệ và lịch sử đơn chỉ đọc.</summary>
internal sealed class FrmHoSoKhachHang : Form
{
    /// <summary>Hiển thị snapshot đơn từ API, không sửa theo tên hoặc giá bánh hiện hành.</summary>
    public FrmHoSoKhachHang(PhanHoiHoSoKhachHang hoSo)
    {
        Text = "Hồ sơ khách hàng";
        Size = new Size(900, 600);
        MinimumSize = new Size(760, 500);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        Font = Theme.Body;
        Padding = new Padding(24);
        MinimizeBox = false;
        MaximizeBox = false;
        var khach = hoSo.KhachHang;
        var lienHe = Theme.Label($"KH{khach.MaKhachHang} · {khach.HoTen}\n{khach.SoDienThoai} · {khach.Email ?? "Chưa có email"}", 11, Theme.Ink, true);
        lienHe.Dock = DockStyle.Top;
        lienHe.Height = 95;
        var bang = Theme.Grid("Mã đơn", "Ngày đặt", "Tổng COD", "Trạng thái");
        bang.Name = "LichSuDonKhachHang";
        bang.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        foreach (var don in hoSo.CacDon)
        {
            bang.Rows.Add(don.MaDon, don.ThoiDiemTao.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                don.TongCOD.ToString("N2") + " ₫", TenTrangThaiDon(don.TrangThaiDon));
        }

        var thongBao = Theme.Label(hoSo.CacDon.Count == 0 ? "Khách chưa có đơn hàng." : $"Lịch sử đặt bánh · {hoSo.CacDon.Count} đơn", 10, Theme.Muted);
        thongBao.Dock = DockStyle.Top;
        thongBao.Height = 40;
        Controls.Add(bang);
        Controls.Add(thongBao);
        Controls.Add(lienHe);
    }

    /// <summary>Đổi mã trạng thái đơn thành nhãn dễ đọc.</summary>
    private static string TenTrangThaiDon(string trangThai)
    {
        return trangThai switch
        {
            "CHO_XAC_NHAN" => "Chờ xác nhận", "DA_XAC_NHAN" => "Đã xác nhận",
            "DANG_LAM" => "Đang chuẩn bị", "DANG_GIAO" => "Đang giao",
            "GIAO_THAT_BAI" => "Giao thất bại", "HOAN_THANH" => "Hoàn thành",
            "DA_HUY" => "Đã hủy", "TU_CHOI" => "Đã từ chối", _ => trangThai
        };
    }
}
