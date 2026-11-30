using System.Drawing.Drawing2D;

namespace LoViSong.Desktop.DungChung;

/// <summary>Viền và khoảng đệm chung; giữ nguyên control nhập liệu cùng sự kiện nghiệp vụ bên trong.</summary>
internal sealed class KhungNhapLieu : Panel
{
    private readonly Control oNhap;
    private readonly Label? goiY;

    /// <summary>Bọc ô native, căn giữa theo chiều cao và tô viền khi có focus.</summary>
    public KhungNhapLieu(Control dieuKhien)
    {
        oNhap = dieuKhien;
        DoubleBuffered = true;
        BackColor = Color.White;
        Size = new Size(dieuKhien.Width, Math.Max(44, dieuKhien.Height));
        TabStop = false;
        if (oNhap is TextBox vanBan)
        {
            vanBan.BorderStyle = BorderStyle.None;
        }
        else if (oNhap is ComboBox danhSach)
        {
            danhSach.FlatStyle = FlatStyle.Flat;
            danhSach.BackColor = Color.White;
        }
        else if (oNhap is NumericUpDown so)
        {
            so.BorderStyle = BorderStyle.None;
        }
        oNhap.Dock = DockStyle.None;
        oNhap.Margin = Padding.Empty;
        oNhap.BackColor = Color.White;
        oNhap.ForeColor = Theme.Ink;
        oNhap.Enter += (_, _) => Invalidate();
        oNhap.Leave += (_, _) => Invalidate();
        Controls.Add(oNhap);
        if (oNhap is TextBox { PlaceholderText.Length: > 0 } timKiem)
        {
            goiY = new Label
            {
                Text = timKiem.PlaceholderText, Font = timKiem.Font, ForeColor = Theme.Muted,
                BackColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true,
                TabStop = false, UseMnemonic = false
            };
            goiY.Click += (_, _) => timKiem.Focus();
            timKiem.TextChanged += (_, _) => CapNhatGoiY();
            timKiem.Enter += (_, _) => CapNhatGoiY();
            timKiem.Leave += (_, _) => CapNhatGoiY();
            Controls.Add(goiY);
            CapNhatGoiY();
        }
    }

    /// <summary>Giữ gợi ý tìm kiếm hiển thị rõ trong ô không có viền native.</summary>
    private void CapNhatGoiY()
    {
        if (goiY is null) return;
        goiY.Visible = oNhap.Text.Length == 0 && !oNhap.Focused;
        goiY.BringToFront();
    }

    /// <summary>Căn ô đơn dòng ở giữa; ô nhiều dòng nhận đủ vùng nhập sau khoảng đệm.</summary>
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (oNhap is null) return;
        int chieuCao = oNhap is TextBox { Multiline: true } ? Math.Max(24, Height - 22) : oNhap.PreferredSize.Height;
        oNhap.SetBounds(12, Math.Max(5, (Height - chieuCao) / 2), Math.Max(20, Width - 24), chieuCao);
        if (goiY is not null) goiY.Bounds = oNhap.Bounds;
    }

    /// <summary>Vẽ khung hồng nhạt; focus có viền đậm để vẫn rõ khi dùng bàn phím.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 6 || Height < 6) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);
        using var vien = Theme.DuongBoGoc(new Rectangle(1, 1, Width - 3, Height - 3), 9);
        using var nen = new SolidBrush(Color.White);
        using var but = new Pen(ContainsFocus ? Theme.Pink : ColorTranslator.FromHtml("#DCCBD2"), ContainsFocus ? 1.6f : 1f);
        e.Graphics.FillPath(nen, vien);
        e.Graphics.DrawPath(but, vien);
    }
}
