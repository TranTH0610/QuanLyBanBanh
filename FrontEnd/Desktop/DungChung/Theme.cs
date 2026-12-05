using System.Drawing.Drawing2D;

namespace LoViSong.Desktop.DungChung;

internal static class Theme
{
    public static readonly Color Pink = ColorTranslator.FromHtml("#B33961");
    public static readonly Color DarkPink = ColorTranslator.FromHtml("#912748");
    public static readonly Color Soft = ColorTranslator.FromHtml("#FBEAF0");
    public static readonly Color Background = ColorTranslator.FromHtml("#FCF9FA");
    public static readonly Color Ink = ColorTranslator.FromHtml("#342A2D");
    public static readonly Color Muted = ColorTranslator.FromHtml("#75666C");
    public static readonly Color Line = ColorTranslator.FromHtml("#EEDEE3");
    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font Bold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Heading = new("Segoe UI", 20f, FontStyle.Bold);

    /// <summary>Hiển thị tiền theo tiếng Việt; chỉ hiện phần lẻ khi có, không làm mất giá trị.</summary>
    public static string Tien(decimal soTien)
    {
        string dinhDang = decimal.Truncate(soTien) == soTien ? "N0" : "N2";
        return soTien.ToString(dinhDang, System.Globalization.CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
    }
    /// <summary>Tạo nhãn theo kiểu chữ chung, không xử lý dấu & như phím tắt.</summary>
    public static Label Label(string text, float size=10, Color? color=null, bool bold=false)
    {
        return new Label
        {
            Text = text, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point),
            ForeColor = color ?? Ink, AutoSize = false, Size = new Size(300,28),
            TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, UseCompatibleTextRendering = false
        };
    }

    /// <summary>Tạo nút chính/phụ với cùng chiều cao và góc bo.</summary>
    public static Button Button(string text, bool secondary=false)
    {
        var button = new NutBoGoc(secondary) { Text=text, AutoSize=false, Size=new Size(150,44), Margin=new Padding(0,0,12,0), BackColor=secondary?Color.White:Pink, ForeColor=secondary?Pink:Color.White, Font=Bold, Cursor=Cursors.Hand, UseVisualStyleBackColor=false, TabStop=true, AccessibleName=text };
        button.FlatAppearance.BorderColor=secondary?Line:Pink;
        button.FlatAppearance.MouseOverBackColor=secondary?Soft:DarkPink;
        return button;
    }
    /// <summary>Giữ TextBox native để các trang tiếp tục dùng Text, sự kiện và tên control hiện có.</summary>
    public static TextBox Search(string placeholder)
    {
        return new TextBox { PlaceholderText=placeholder, Font=Body, Size=new Size(300,32), BorderStyle=BorderStyle.FixedSingle, AccessibleName=placeholder };
    }

    /// <summary>Tạo đường vẽ bo góc dùng chung cho ô nhập, nút và thao tác bảng.</summary>
    public static GraphicsPath DuongBoGoc(Rectangle khung, int banKinh)
    {
        var duong = new GraphicsPath();
        int duongKinh = Math.Max(2, Math.Min(banKinh * 2, Math.Min(khung.Width, khung.Height)));
        duong.AddArc(khung.Left, khung.Top, duongKinh, duongKinh, 180, 90);
        duong.AddArc(khung.Right - duongKinh, khung.Top, duongKinh, duongKinh, 270, 90);
        duong.AddArc(khung.Right - duongKinh, khung.Bottom - duongKinh, duongKinh, duongKinh, 0, 90);
        duong.AddArc(khung.Left, khung.Bottom - duongKinh, duongKinh, duongKinh, 90, 90);
        duong.CloseFigure();
        return duong;
    }

    /// <summary>Bọc ô nhập nhưng giữ docking, vị trí và tên/sự kiện của control gốc.</summary>
    public static Control BocONhap(Control oNhap)
    {
        return new KhungNhapLieu(oNhap);
    }

    /// <summary>Nhãn nằm trên bộ lọc, ô nhập cao 44px và không bị lệch với nút.</summary>
    public static Panel TruongLoc(string nhan, Control oNhap, int chieuRong)
    {
        var truong = new Panel { Size = new Size(chieuRong, 74), BackColor = Background };
        var label = Label(nhan, 9, Muted, true);
        label.SetBounds(0, 0, chieuRong, 23);
        var khung = BocONhap(oNhap);
        khung.SetBounds(0, 28, chieuRong, 44);
        truong.Controls.Add(khung);
        truong.Controls.Add(label);
        return truong;
    }

    /// <summary>Áp dụng cùng kiểu ô nhập cho các form; không đổi dữ liệu hoặc xử lý sự kiện.</summary>
    public static void DinhDangONhap(Control goc)
    {
        foreach (Control con in goc.Controls.Cast<Control>().ToArray())
        {
            if (con is KhungNhapLieu) continue;
            if (con is TextBox or ComboBox or DateTimePicker or NumericUpDown)
            {
                var viTri = con.Bounds;
                var dock = con.Dock;
                var anchor = con.Anchor;
                var le = con.Margin;
                int thuTu = goc.Controls.GetChildIndex(con);
                var oTrongBang = goc is TableLayoutPanel bang ? bang.GetPositionFromControl(con) : new TableLayoutPanelCellPosition(-1, -1);
                goc.Controls.Remove(con);
                var khung = BocONhap(con);
                khung.Bounds = new Rectangle(viTri.Location, new Size(viTri.Width, Math.Max(40, viTri.Height)));
                khung.Dock = dock;
                khung.Anchor = anchor;
                khung.Margin = le;
                khung.TabIndex = con.TabIndex;
                if (goc is TableLayoutPanel boCuc) boCuc.Controls.Add(khung, oTrongBang.Column, oTrongBang.Row);
                else goc.Controls.Add(khung);
                goc.Controls.SetChildIndex(khung, thuTu);
            }
            else DinhDangONhap(con);
        }
    }

    /// <summary>Bảng có hàng thoáng, header rõ và giữ chiều cao tối thiểu khi tự co theo nội dung.</summary>
    public static DataGridView Grid(params string[] columns)
    {
        var grid = new DataGridView { Dock=DockStyle.Fill, ReadOnly=true, AllowUserToAddRows=false, AllowUserToDeleteRows=false, AllowUserToResizeRows=false, RowHeadersVisible=false, MultiSelect=false, SelectionMode=DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill, BorderStyle=BorderStyle.None, BackgroundColor=Color.White, GridColor=Line, EnableHeadersVisualStyles=false, ColumnHeadersHeight=44, ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing, Font=Body, AccessibleName="Danh sách dữ liệu" };
        grid.DefaultCellStyle.BackColor=Color.White;
        grid.DefaultCellStyle.ForeColor=Ink;
        grid.DefaultCellStyle.SelectionBackColor=Soft;
        grid.DefaultCellStyle.SelectionForeColor=DarkPink;
        grid.DefaultCellStyle.Padding=new Padding(10,5,10,5);
        grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
        grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle { BackColor=ColorTranslator.FromHtml("#FAF3F6"), ForeColor=Muted, Font=new Font("Segoe UI",9f), Padding=new Padding(10,0,10,0), SelectionBackColor=Soft };
        grid.RowTemplate.Height=56;
        grid.RowTemplate.MinimumHeight=50;
        grid.ColumnHeadersHeight=48;
        grid.ColumnHeadersDefaultCellStyle.Font=Bold;
        grid.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.False;
        grid.AlternatingRowsDefaultCellStyle.BackColor=ColorTranslator.FromHtml("#FFFCFD");
        grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        foreach(var name in columns)
        {
            int rongTieuDe = TextRenderer.MeasureText(name, Bold).Width + 28;
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name=name, HeaderText=name, MinimumWidth=Math.Max(80, rongTieuDe), SortMode=DataGridViewColumnSortMode.NotSortable });
        }
        return grid;
    }
    /// <summary>Thao tác trong bảng hiển thị dạng nút có nền/viền thay cho chữ nhỏ rời rạc.</summary>
    public static void ActionColumn(DataGridView grid,string text)
    {
        string tieuDe = grid.Columns.OfType<DataGridViewButtonColumn>().Any() ? "" : "Thao tác";
        int cot = grid.Columns.Add(new DataGridViewButtonColumn { HeaderText=tieuDe, Text=text, UseColumnTextForButtonValue=true, FlatStyle=FlatStyle.Flat, Width=124, MinimumWidth=112, AutoSizeMode=DataGridViewAutoSizeColumnMode.None });
        grid.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex != cot) return;
            e.PaintBackground(e.CellBounds, true);
            var o = new Rectangle(e.CellBounds.X + 9, e.CellBounds.Y + 9, e.CellBounds.Width - 18, e.CellBounds.Height - 18);
            using var vien = DuongBoGoc(o, 7);
            using var nen = new SolidBrush(Soft);
            using var but = new Pen(Line);
            e.Graphics!.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.FillPath(nen, vien);
            e.Graphics.DrawPath(but, vien);
            using var chu = new Font("Segoe UI", 9f, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, text, chu, o, Pink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            e.Handled = true;
        };
    }
    /// <summary>Đặt bảng trong thẻ trắng có khoảng đệm và viền bo góc.</summary>
    public static Control ListPanel(DataGridView grid,Control? toolbar=null)
    {
        var panel=new RoundedPanel { Dock=DockStyle.Fill, Padding=new Padding(18) };
        var layout=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=toolbar is null?1:2, BackColor=Color.White };
        if(toolbar is not null) { layout.RowStyles.Add(new RowStyle(SizeType.Absolute,62));layout.Controls.Add(toolbar,0,0); }
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        layout.Controls.Add(grid,0,toolbar is null?0:1);panel.Controls.Add(layout);return panel;
    }
    /// <summary>Căn ô lọc có nhãn và nút theo cùng một hàng; nhóm chỉ có nút giữ bố cục gọn.</summary>
    public static FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var panel=new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.LeftToRight, WrapContents=false, BackColor=Background, Margin=Padding.Empty, Padding=new Padding(0,6,0,6) };
        bool coBoLoc = controls.Any(control => control is TextBox or ComboBox or DateTimePicker or NumericUpDown);
        foreach(var c in controls)
        {
            Control hienThi = c is TextBox or ComboBox or DateTimePicker or NumericUpDown
                ? TruongLoc(c is ComboBox ? "Trạng thái" : "Tìm kiếm", c, c.Width) : c;
            hienThi.Margin=new Padding(0,coBoLoc && c is Button ? 28 : 0,12,0);
            panel.Controls.Add(hienThi);
        }
        return panel;
    }
    /// <summary>Dựng thẻ chỉ số với vùng chữ theo kích thước thực của từng thẻ.</summary>
    public static Control Stats(params (string Label, string Value, string Hint)[] items)
    {
        var bang = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 130, ColumnCount = items.Length,
            RowCount = 1, Margin = Padding.Empty, BackColor = Background
        };
        for (int viTri = 0; viTri < items.Length; viTri++)
        {
            bang.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / items.Length));
            var the = new RoundedPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(18),
                Margin = new Padding(viTri == 0 ? 0 : 7, 0, viTri == items.Length - 1 ? 0 : 7, 0)
            };
            var tieuDe = Label(items[viTri].Label, 9, Muted);
            var giaTri = Label(items[viTri].Value, 21, Ink, true);
            var ghiChu = Label(items[viTri].Hint, 8, Muted);
            tieuDe.AutoEllipsis = true;
            ghiChu.AutoEllipsis = true;
            the.Controls.AddRange([tieuDe, giaTri, ghiChu]);
            // Không để chiều rộng mặc định 300px của Label vượt mép thẻ khi cửa sổ nhỏ.
            the.SizeChanged += (_, _) =>
            {
                int rong = Math.Max(1, the.ClientSize.Width - the.Padding.Horizontal);
                tieuDe.SetBounds(18, 18, rong, 25);
                giaTri.SetBounds(18, 43, rong, 43);
                ghiChu.SetBounds(18, 86, rong, 25);
                CanChuChiSo(giaTri);
            };
            bang.Controls.Add(the, viTri, 0);
        }
        return bang;
    }
    /// <summary>Co chữ chỉ số theo cả chiều rộng và chiều cao thực tế, giữ đủ nét ở DPI lớn.</summary>
    private static void CanChuChiSo(Label nhan)
    {
        if (nhan.ClientSize.Width <= 0) return;
        float coChu = 21f;
        Font chuMoi = new("Segoe UI", coChu, FontStyle.Bold);
        Size kichThuocChu = TextRenderer.MeasureText(nhan.Text, chuMoi);
        while (coChu > 11f && (kichThuocChu.Width > nhan.ClientSize.Width
            || kichThuocChu.Height > nhan.ClientSize.Height - 2))
        {
            chuMoi.Dispose();
            coChu -= 0.5f;
            chuMoi = new Font("Segoe UI", coChu, FontStyle.Bold);
            kichThuocChu = TextRenderer.MeasureText(nhan.Text, chuMoi);
        }
        if (Math.Abs(nhan.Font.Size - coChu) < 0.1f)
        {
            chuMoi.Dispose();
            return;
        }
        Font chuCu = nhan.Font;
        nhan.Font = chuMoi;
        chuCu.Dispose();
    }
    /// <summary>Xếp vùng theo chiều dọc; chiều cao 0 tự giãn cho bộ lọc xuống hàng, -1 nhận phần còn lại.</summary>
    public static Panel Vertical(params (Control Control,int Height)[] items)
    {
        var panel=new Panel { Dock=DockStyle.Fill,BackColor=Background };
        var table=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=items.Length,BackColor=Background,Margin=Padding.Empty };
        for(int i=0;i<items.Length;i++)
        {
            table.RowStyles.Add(items[i].Height < 0 ? new RowStyle(SizeType.Percent,100)
                : items[i].Height == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Absolute,items[i].Height));
            items[i].Control.Dock=DockStyle.Fill;items[i].Control.Margin=new Padding(0,0,0,i==items.Length-1?0:20);table.Controls.Add(items[i].Control,0,i);
        }
        panel.Controls.Add(table);return panel;
    }
    /// <summary>Tô màu trạng thái kèm nhãn chữ để người dùng vẫn phân biệt được nội dung.</summary>
    public static void PaintStatus(DataGridView grid,int index)
    {
        grid.CellFormatting+=(_,e)=>
        {
            if(e.ColumnIndex!=index||e.Value is null)return;
            var text=e.Value.ToString()??"";
            e.CellStyle!.ForeColor = text is "Hoạt động" or "Đủ tiền" or "Hoàn thành" or "Còn bánh" or "Đang bán"
                ? Color.FromArgb(37,107,77) : text is "Đã khóa" or "Tạm ngừng" or "Hết hàng" ? Muted
                : text.Contains("Thiếu") || text.Contains("Thất bại") ? Color.FromArgb(163,38,59) : Pink;
        };
    }
}

internal sealed class RoundedPanel : Panel
{
    public RoundedPanel(){DoubleBuffered=true;BackColor=Color.White;}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);if(Width<4||Height<4)return;
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using var pen=new Pen(Theme.Line);
        e.Graphics.Clear(Parent?.BackColor??Theme.Background);
        using var path=new GraphicsPath();
        const int diameter=20;
        path.AddArc(0,0,diameter,diameter,180,90);
        path.AddArc(Width-diameter-1,0,diameter,diameter,270,90);
        path.AddArc(Width-diameter-1,Height-diameter-1,diameter,diameter,0,90);
        path.AddArc(0,Height-diameter-1,diameter,diameter,90,90);
        path.CloseFigure();
        using var fill=new SolidBrush(Color.White);
        e.Graphics.FillPath(fill,path);
        e.Graphics.DrawPath(pen,path);
    }
}

internal abstract class DesignPage : UserControl
{
    protected readonly Panel Body=new() { Dock=DockStyle.Fill };
    protected readonly Panel Heading=new() { Dock=DockStyle.Fill };

    /// <summary>Dựng tiêu đề theo chiều cao chữ thực tế, giữ đủ dấu và nét dưới ở DPI của Windows.</summary>
    protected DesignPage(string title,string subtitle)
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        Font = Theme.Body;
        AutoScaleMode = AutoScaleMode.Dpi;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(28, 22, 28, 26),
            ColumnCount = 1, RowCount = 2
        };
        var titleLabel = Theme.Label(title, 20, Theme.Ink, true);
        var sub = Theme.Label(subtitle, 9, Theme.Muted);
        titleLabel.Name = "TieuDeTrang";
        sub.Name = "MoTaTrang";
        int caoTieuDe = TextRenderer.MeasureText(title, titleLabel.Font).Height + 6;
        int caoMoTa = TextRenderer.MeasureText(subtitle, sub.Font).Height + 6;
        titleLabel.SetBounds(0, 0, 760, caoTieuDe);
        sub.SetBounds(0, caoTieuDe + 4, 920, caoMoTa);
        titleLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        sub.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(86, sub.Bottom + 14)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Heading.Controls.Add(titleLabel);
        Heading.Controls.Add(sub);
        root.Controls.Add(Heading, 0, 0);
        root.Controls.Add(Body, 0, 1);
        Controls.Add(root);
    }
}
