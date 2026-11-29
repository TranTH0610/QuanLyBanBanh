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
    public static readonly Font Bold = new("Segoe UI Semibold", 10f);
    public static readonly Font Heading = new("Segoe UI Semibold", 20f);
    public static Label Label(string text, float size=10, Color? color=null, bool bold=false)
        => new() { Text=text, Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size), ForeColor=color??Ink, AutoSize=false, Size=new Size(300,28), TextAlign=ContentAlignment.MiddleLeft, UseMnemonic=false };
    public static Button Button(string text, bool secondary=false)
    {
        var button = new Button { Text=text, AutoSize=false, Size=new Size(150,40), FlatStyle=FlatStyle.Flat, BackColor=secondary?Color.White:Pink, ForeColor=secondary?Pink:Color.White, Font=Bold, Cursor=Cursors.Hand, UseVisualStyleBackColor=false, TabStop=true, AccessibleName=text };
        button.FlatAppearance.BorderColor=secondary?Line:Pink;
        button.FlatAppearance.MouseOverBackColor=secondary?Soft:DarkPink;
        return button;
    }
    public static TextBox Search(string placeholder)
        => new() { PlaceholderText=placeholder, Font=Body, Size=new Size(300,32), BorderStyle=BorderStyle.FixedSingle, AccessibleName=placeholder };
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
        grid.RowTemplate.Height=60;
        grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        foreach(var name in columns) grid.Columns.Add(new DataGridViewTextBoxColumn { Name=name, HeaderText=name, MinimumWidth=80, SortMode=DataGridViewColumnSortMode.NotSortable });
        return grid;
    }
    public static void ActionColumn(DataGridView grid,string text)
        => grid.Columns.Add(new DataGridViewButtonColumn { HeaderText="", Text=text, UseColumnTextForButtonValue=true, FlatStyle=FlatStyle.Flat, Width=120, MinimumWidth=110, AutoSizeMode=DataGridViewAutoSizeColumnMode.None, DefaultCellStyle=new DataGridViewCellStyle { ForeColor=Pink, BackColor=Color.White, SelectionForeColor=DarkPink, Padding=new Padding(4,7,4,7), WrapMode=DataGridViewTriState.False, Font=new Font("Segoe UI",9f) } });
    public static Control ListPanel(DataGridView grid,Control? toolbar=null)
    {
        var panel=new RoundedPanel { Dock=DockStyle.Fill, Padding=new Padding(18) };
        var layout=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=toolbar is null?1:2, BackColor=Color.White };
        if(toolbar is not null) { layout.RowStyles.Add(new RowStyle(SizeType.Absolute,62));layout.Controls.Add(toolbar,0,0); }
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        layout.Controls.Add(grid,0,toolbar is null?0:1);panel.Controls.Add(layout);return panel;
    }
    public static FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var panel=new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.LeftToRight, WrapContents=false, BackColor=Color.White, Padding=new Padding(0,8,0,8) };
        foreach(var c in controls){c.Margin=new Padding(0,0,14,0);panel.Controls.Add(c);}return panel;
    }
    public static Control Stats(params (string Label,string Value,string Hint)[] items)
    {
        var table=new TableLayoutPanel { Dock=DockStyle.Top, Height=130, ColumnCount=items.Length, RowCount=1, Margin=Padding.Empty, BackColor=Background };
        for(int i=0;i<items.Length;i++)
        {
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/items.Length));
            var card=new RoundedPanel { Dock=DockStyle.Fill, Padding=new Padding(18), Margin=new Padding(i==0?0:7,0,i==items.Length-1?0:7,0) };
            var label=Label(items[i].Label,9,Muted);label.Dock=DockStyle.Top;label.Height=25;
            var value=Label(items[i].Value,21,Ink,true);value.Dock=DockStyle.Top;value.Height=43;
            var hint=Label(items[i].Hint,8,Muted);hint.Dock=DockStyle.Top;hint.Height=23;
            card.Controls.Add(hint);card.Controls.Add(value);card.Controls.Add(label);table.Controls.Add(card,i,0);
        }
        return table;
    }
    public static Panel Vertical(params (Control Control,int Height)[] items)
    {
        var panel=new Panel { Dock=DockStyle.Fill,BackColor=Background };
        var table=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=items.Length,BackColor=Background,Margin=Padding.Empty };
        for(int i=0;i<items.Length;i++)
        {
            table.RowStyles.Add(items[i].Height<0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,items[i].Height));
            items[i].Control.Dock=DockStyle.Fill;items[i].Control.Margin=new Padding(0,0,0,i==items.Length-1?0:20);table.Controls.Add(items[i].Control,0,i);
        }
        panel.Controls.Add(table);return panel;
    }
    public static void PaintStatus(DataGridView grid,int index)
    {
        grid.CellFormatting+=(_,e)=>
        {
            if(e.ColumnIndex!=index||e.Value is null)return;
            var text=e.Value.ToString()??"";
            e.CellStyle!.ForeColor=text is "Hoạt động" or "Đủ tiền" or "Hoàn thành"?Color.FromArgb(37,107,77):text is "Đã khóa" or "Tạm ngừng"?Muted:text.Contains("Thiếu")||text.Contains("Thất bại")?Color.FromArgb(163,38,59):Pink;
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
    protected DesignPage(string title,string subtitle)
    {
        Dock=DockStyle.Fill;BackColor=Theme.Background;Font=Theme.Body;AutoScaleMode=AutoScaleMode.Dpi;
        var root=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(28,22,28,26),ColumnCount=1,RowCount=2 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,86));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var titleLabel=Theme.Label(title,20,Theme.Ink,true);titleLabel.SetBounds(0,0,760,38);titleLabel.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right;
        var sub=Theme.Label(subtitle,9,Theme.Muted);sub.SetBounds(0,40,920,28);sub.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Right;
        Heading.Controls.Add(titleLabel);Heading.Controls.Add(sub);root.Controls.Add(Heading,0,0);root.Controls.Add(Body,0,1);Controls.Add(root);
    }
}
