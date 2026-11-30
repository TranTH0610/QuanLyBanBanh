using System.Net;
using LoViSong.Contracts.Requests.Admin.UC15_QuanLyBanh;
using LoViSong.Contracts.Responses.DungChung.UC15_QuanLyBanh;
using LoViSong.Contracts.Responses.KhachHang.UC04_XemBanh;
using LoViSong.Desktop.ApiClients.Admin.UC15_QuanLyBanh;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC15_QuanLyBanh;

/// <summary>Biểu mẫu thêm/sửa bánh hoặc điều chỉnh tồn, gửi bất đồng bộ qua API.</summary>
internal sealed class FrmBanh : Form
{
    private readonly KhachQuanLyBanh khachApi;
    private readonly PhanHoiQuanLyBanh? banh;
    private readonly bool dieuChinhTon;
    private readonly Dictionary<string, Control> cacO = new();
    private readonly Label thongBao = Theme.Label("", 9, Color.Firebrick);
    private readonly Button luu = Theme.Button("Xác nhận lưu");
    private bool dangLuu;

    /// <summary>Nhận dữ liệu mới nhất trước khi mở; không cho sửa tồn trong form thông tin.</summary>
    public FrmBanh(KhachQuanLyBanh api, PhanHoiQuanLyBanh? thongTin,
        List<PhanHoiDanhMucBanh> danhMuc, bool suaTon = false)
    {
        khachApi = api;
        banh = thongTin;
        dieuChinhTon = suaTon;
        Text = suaTon ? "Điều chỉnh tồn bánh" : banh is null ? "Thêm bánh mới" : "Cập nhật bánh";
        Font = Theme.Body;
        Load += (_, _) => Theme.DinhDangONhap(this);
        BackColor = Color.White;
        ClientSize = new Size(600, suaTon ? 440 : 710);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        var khung = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 4 };
        khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        khung.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        khung.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        var moTa = Theme.Label(suaTon ? $"{banh!.TenBanh}\nHiện có {banh.SoLuongHienCo} · Đang giữ {banh.SoLuongDangGiu}"
            : "Thông tin kinh doanh hiện hành. Các đơn đã đặt giữ nguyên tên và giá.", 10, Theme.Ink, true);
        moTa.Dock = DockStyle.Fill;
        var cuon = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var bieuMau = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(0, 0, 18, 0) };
        cuon.Controls.Add(bieuMau);
        if (suaTon)
        {
            ThemO(bieuMau, "SoLuongThayDoi", "Số lượng tăng/giảm *", SoNguyen(int.MinValue, int.MaxValue, 0));
            ThemO(bieuMau, "LyDo", "Lý do điều chỉnh *", new TextBox { Multiline = true, MaxLength = 255 }, 85);
        }
        else
        {
            ThemO(bieuMau, "TenBanh", "Tên bánh *", new TextBox { Text = banh?.TenBanh ?? "", MaxLength = 150 });
            var chonDanhMuc = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = "TenDanhMuc",
                ValueMember = "MaDanhMuc",
                BindingContext = new BindingContext()
            };
            chonDanhMuc.DataSource = danhMuc;
            if (banh is not null) chonDanhMuc.SelectedValue = banh.MaDanhMuc;
            ThemO(bieuMau, "MaDanhMuc", "Danh mục *", chonDanhMuc);
            ThemO(bieuMau, "DonGia", "Đơn giá (đồng) *", new NumericUpDown
            {
                Minimum = 0, Maximum = 999999999999.99m, DecimalPlaces = 2, ThousandsSeparator = true,
                Value = banh?.DonGiaHienHanh ?? 45000m
            });
            if (banh is null) ThemO(bieuMau, "SoLuongBanDau", "Số lượng ban đầu *", SoNguyen(0, int.MaxValue, 0));
            ThemO(bieuMau, "MoTa", "Mô tả", new TextBox { Multiline = true, MaxLength = 500, Text = banh?.MoTa ?? "" }, 80);
            ThemO(bieuMau, "HinhAnh", "Đường dẫn ảnh / URL HTTP(S)", new TextBox { MaxLength = 300, Text = banh?.DuongDanHinhAnh ?? "" });
            var trangThai = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            trangThai.Items.AddRange(["Đang bán", "Tạm ngừng", "Hết hàng"]);
            trangThai.SelectedIndex = banh?.TrangThaiBan == "TAM_NGUNG" ? 1 : banh?.TrangThaiBan == "HET_HANG" ? 2 : 0;
            ThemO(bieuMau, "TrangThaiBan", "Trạng thái bán *", trangThai);
        }
        thongBao.Name = "ThongBaoBanh";
        thongBao.Dock = DockStyle.Fill;
        luu.Name = "LuuBanh";
        luu.Width = 170;
        var huy = Theme.Button("Hủy", true);
        huy.DialogResult = DialogResult.Cancel;
        CancelButton = huy;
        var cacNut = Theme.Toolbar(luu, huy);
        cacNut.Padding = Padding.Empty;
        cacNut.BackColor = BackColor;
        khung.Controls.Add(moTa, 0, 0);
        khung.Controls.Add(cuon, 0, 1);
        khung.Controls.Add(thongBao, 0, 2);
        khung.Controls.Add(cacNut, 0, 3);
        Controls.Add(khung);
        luu.Click += async (_, _) => await LuuAsync();
        FormClosing += (_, suKien) => { if (dangLuu) suKien.Cancel = true; };
    }

    /// <summary>Tạo ô số nguyên đúng giới hạn INT, cho phép lượng điều chỉnh âm.</summary>
    private static NumericUpDown SoNguyen(int nhoNhat, int lonNhat, int giaTri)
    {
        return new NumericUpDown { Minimum = nhoNhat, Maximum = lonNhat, Value = giaTri, ThousandsSeparator = true };
    }

    /// <summary>Đặt nhãn, tên truy cập và khoảng cách nhất quán trong vùng cuộn.</summary>
    private void ThemO(TableLayoutPanel form, string ten, string nhan, Control oNhap, int chieuCao = 36)
    {
        var label = Theme.Label(nhan, 9, Theme.Ink, true);
        label.Dock = DockStyle.Fill;
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        form.Controls.Add(label, 0, form.RowCount++);
        oNhap.Name = ten;
        oNhap.AccessibleName = nhan;
        oNhap.Dock = DockStyle.Fill;
        oNhap.Margin = new Padding(0, 0, 0, 12);
        form.RowStyles.Add(new RowStyle(SizeType.Absolute, chieuCao + 12));
        form.Controls.Add(oNhap, 0, form.RowCount++);
        cacO.Add(ten, oNhap);
    }

    /// <summary>Kiểm tra dữ liệu cơ bản, chặn gửi lặp và giữ form khi lỗi nghiệp vụ.</summary>
    internal async Task LuuAsync()
    {
        if (dangLuu || !luu.Enabled) return;
        dangLuu = true;
        luu.Enabled = false;
        bool thanhCong = false;
        bool ketQuaChuaRo = false;
        try
        {
            if (dieuChinhTon)
            {
                await khachApi.DieuChinhAsync(banh!.MaBanh, new YeuCauDieuChinhTon
                {
                    SoLuongThayDoi = (int)((NumericUpDown)cacO["SoLuongThayDoi"]).Value,
                    LyDo = cacO["LyDo"].Text.Trim()
                }, CancellationToken.None);
            }
            else
            {
                var danhMuc = ((ComboBox)cacO["MaDanhMuc"]).SelectedValue;
                if (danhMuc is not int maDanhMuc) throw new ArgumentException("Vui lòng chọn danh mục đang hoạt động.");
                var thongTin = new YeuCauThemBanh
                {
                    MaDanhMuc = maDanhMuc, TenBanh = cacO["TenBanh"].Text.Trim(),
                    DonGia = ((NumericUpDown)cacO["DonGia"]).Value, MoTa = cacO["MoTa"].Text.Trim(),
                    HinhAnh = cacO["HinhAnh"].Text.Trim(),
                    TrangThaiBan = ((ComboBox)cacO["TrangThaiBan"]).SelectedIndex switch
                    {
                        1 => "TAM_NGUNG", 2 => "HET_HANG", _ => "DANG_BAN"
                    },
                    SoLuongBanDau = banh is null ? (int)((NumericUpDown)cacO["SoLuongBanDau"]).Value : 0
                };
                if (banh is null) await khachApi.ThemAsync(thongTin, CancellationToken.None);
                else await khachApi.CapNhatAsync(banh.MaBanh, thongTin, CancellationToken.None);
            }
            thanhCong = true;
        }
        catch (HttpRequestException loi)
        {
            ketQuaChuaRo = loi.StatusCode is null;
            thongBao.Text = ketQuaChuaRo ? "Mất kết nối. Đóng form và tải lại danh sách để kiểm tra kết quả trước khi thao tác tiếp." : loi.Message;
        }
        catch (Exception loi) when (loi is ArgumentException or UnauthorizedAccessException or OperationCanceledException or InvalidOperationException)
        {
            ketQuaChuaRo = loi is OperationCanceledException;
            thongBao.Text = ketQuaChuaRo ? "Quá hạn. Đóng form và tải lại để kiểm tra kết quả." : loi.Message;
        }
        finally
        {
            dangLuu = false;
            luu.Enabled = !thanhCong && !ketQuaChuaRo;
        }
        if (thanhCong)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
