using System.Drawing.Drawing2D;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin;

/// <summary>Vẽ doanh thu từng ngày từ báo cáo API, không tự sinh hoặc tính dữ liệu nghiệp vụ.</summary>
internal sealed class BieuDoDoanhThu : Control
{
    private readonly IReadOnlyList<(DateTime Ngay, decimal DoanhThu)> cacNgay;

    /// <summary>Nhận bảy ngày đã đọc; mô tả đầy đủ số tiền cho trình đọc màn hình.</summary>
    public BieuDoDoanhThu(IReadOnlyList<(DateTime Ngay, decimal DoanhThu)> duLieu)
    {
        cacNgay = duLieu;
        Name = "BieuDoDoanhThuTongQuan";
        DoubleBuffered = true;
        BackColor = Color.White;
        Font = Theme.Body;
        AccessibleName = "Doanh thu COD từng ngày";
        AccessibleDescription = string.Join("; ", cacNgay.Select(ngay => $"{ngay.Ngay:dd/MM/yyyy}: {Theme.Tien(ngay.DoanhThu)}"));
    }

    /// <summary>Căn chữ bằng GDI như Label/bảng, chia trục theo số liệu thật và tránh chia cho 0.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (cacNgay.Count == 0 || Width < 100 || Height < 70) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var vung = new Rectangle(4, 22, Width - 8, Height - 52);
        decimal caoNhat = Math.Max(1m, cacNgay.Max(ngay => ngay.DoanhThu));
        using var duongKe = new Pen(Theme.Line);
        using var cot = new SolidBrush(Color.FromArgb(224, 144, 173));
        using var chu = new Font("Segoe UI", 9f, FontStyle.Regular);
        for (int muc = 0; muc < 3; muc++)
        {
            int y = vung.Top + vung.Height * muc / 2;
            e.Graphics.DrawLine(duongKe, vung.Left, y, vung.Right, y);
        }
        int rongO = vung.Width / cacNgay.Count;
        for (int viTri = 0; viTri < cacNgay.Count; viTri++)
        {
            var ngay = cacNgay[viTri];
            int caoCot = (int)(ngay.DoanhThu / caoNhat * Math.Max(0, vung.Height - 22));
            int rongCot = Math.Min(30, rongO / 2);
            int x = vung.Left + viTri * rongO;
            if (caoCot > 0)
            {
                e.Graphics.FillRectangle(cot, x + (rongO - rongCot) / 2, vung.Bottom - caoCot, rongCot, caoCot);
            }
            var oSoTien = new Rectangle(x, vung.Bottom - caoCot - 22, rongO, 22);
            string soTien = ngay.DoanhThu >= 1000000m ? (ngay.DoanhThu / 1000000m).ToString("0.#") + " tr"
                : ngay.DoanhThu >= 1000m ? (ngay.DoanhThu / 1000m).ToString("0.#") + "k" : ngay.DoanhThu.ToString("0.##");
            TextRenderer.DrawText(e.Graphics, soTien, chu, oSoTien, Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(e.Graphics, ngay.Ngay.ToString("dd/MM"), chu,
                new Rectangle(x, vung.Bottom + 5, rongO, 24), Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
