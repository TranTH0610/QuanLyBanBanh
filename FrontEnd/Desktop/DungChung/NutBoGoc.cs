using System.Drawing.Drawing2D;

namespace LoViSong.Desktop.DungChung;

/// <summary>Nút native có góc bo, hover và focus thống nhất cho các trang Desktop.</summary>
internal sealed class NutBoGoc : Button
{
    private readonly bool laNutPhu;
    private bool dangDiChuot;

    /// <summary>Giữ nguyên sự kiện Click, phím tắt và DialogResult của Button.</summary>
    public NutBoGoc(bool nutPhu)
    {
        laNutPhu = nutPhu;
        DoubleBuffered = true;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
    }

    /// <summary>Cập nhật trạng thái hover mà không đổi hành vi nút.</summary>
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        dangDiChuot = true;
        Invalidate();
    }

    /// <summary>Trả màu nền về bình thường khi rời chuột.</summary>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        dangDiChuot = false;
        Invalidate();
    }

    /// <summary>Vẽ nút bo góc và viền focus; disabled vẫn đọc được nhãn.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);
        Color mauNen = laNutPhu ? (dangDiChuot ? Theme.Soft : Color.White) : (dangDiChuot ? Theme.DarkPink : Theme.Pink);
        Color mauChu = laNutPhu ? Theme.Pink : Color.White;
        if (!Enabled)
        {
            mauNen = Theme.Soft;
            mauChu = Theme.Muted;
        }
        using var khung = Theme.DuongBoGoc(new Rectangle(1, 1, Width - 3, Height - 3), 9);
        using var nen = new SolidBrush(mauNen);
        using var vien = new Pen(laNutPhu ? Theme.Line : mauNen);
        e.Graphics.FillPath(nen, khung);
        e.Graphics.DrawPath(vien, khung);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, mauChu,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues)
        {
            using var focus = Theme.DuongBoGoc(new Rectangle(4, 4, Width - 9, Height - 9), 7);
            using var but = new Pen(laNutPhu ? Theme.Pink : Color.White, 1.4f);
            e.Graphics.DrawPath(but, focus);
        }
    }
}
