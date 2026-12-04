using System.Drawing.Drawing2D;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Desktop.DungChung;
using LoViSong.Desktop.Admin.UC10_DoiSoatCOD;
using LoViSong.Desktop.Admin.UC11_QuanLyNhanVien;
using LoViSong.Desktop.Admin.UC12_BaoCaoThongKe;
using LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;
using LoViSong.Desktop.Admin.UC15_QuanLyBanh;

namespace LoViSong.Desktop.Admin;

internal sealed class FrmQuanLy : Form
{
    private readonly Panel content=new() { Dock=DockStyle.Fill };
    private readonly Label breadcrumb=Theme.Label("Quản lý cửa hàng  /  Tổng quan",10);
    private readonly Dictionary<string,NavButton> navigation=[];
    private readonly PhanHoiDangNhap? phienHienTai;

    public FrmQuanLy(PhanHoiDangNhap? phien = null)
    {
        phienHienTai = phien;
        Text="LÒ VI SÓNG — Quản lý tiệm bánh";Font=Theme.Body;ForeColor=Theme.Ink;BackColor=Theme.Background;StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(1360,850);MinimumSize=new Size(1120,740);AutoScaleMode=AutoScaleMode.Dpi;
        var root=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Margin=Padding.Empty };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,245));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,78));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var sidebar=new Panel { Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(15,22,15,18),Margin=Padding.Empty };sidebar.Paint+=(_,e)=>{using var pen=new Pen(Theme.Line);e.Graphics.DrawLine(pen,sidebar.Width-1,0,sidebar.Width-1,sidebar.Height);};
        var logo=Theme.Label("LÒ VI SÓNG",17,Theme.DarkPink,true);logo.Dock=DockStyle.Top;logo.Height=43;
        var strap=Theme.Label("BAKERY & SWEET MOMENTS",6.7f,Theme.Pink);strap.Dock=DockStyle.Top;strap.Height=22;
        var nav=new FlowLayoutPanel { Dock=DockStyle.Top,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoSize=true,Padding=new Padding(0,22,0,0) };
        var menu=new[]{("overview","Tổng quan"),("cakes","Quản lý bánh"),("stock","Tồn bánh"),("staff","Quản lý nhân viên"),("customers","Quản lý khách hàng"),("cod","Đối soát COD"),("reports","Báo cáo thống kê")};
        foreach(var (key,label) in menu){var b=new NavButton(label,key){Size=new Size(214,46),Margin=new Padding(0,0,0,7)};b.Click+=(_,_)=>ShowPage(key);navigation[key]=b;nav.Controls.Add(b);}
        var footer = Theme.Label(
            "LÒ VI SÓNG\nMột chút ngọt ngào mỗi ngày.",
            8.5f, Theme.Muted);
        footer.Dock = DockStyle.Bottom;
        footer.Height = 70;
        sidebar.Controls.Add(nav);sidebar.Controls.Add(strap);sidebar.Controls.Add(logo);sidebar.Controls.Add(footer);
        root.Controls.Add(sidebar,0,0);root.SetRowSpan(sidebar,2);
        var header=new Panel { Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(28,0,28,0),Margin=Padding.Empty };
        breadcrumb.Dock=DockStyle.Fill;
        var user = Theme.Label("MA    Quản lý cửa hàng\n         Quản trị viên", 9, Theme.DarkPink, true);
        user.Name = "TaiKhoanDangNhap";
        user.Dock = DockStyle.Right;
        user.Width = 190;
        header.Controls.Add(breadcrumb);header.Controls.Add(user);header.Paint+=(_,e)=>{using var pen=new Pen(Theme.Line);e.Graphics.DrawLine(pen,0,header.Height-1,header.Width,header.Height-1);};root.Controls.Add(header,1,0);root.Controls.Add(content,1,1);Controls.Add(root);ShowPage("overview");
    }
    /// <summary>Hiển thị danh tính quản lý từ phiên API, giữ dữ liệu nghiệp vụ mẫu như hiện tại.</summary>
    public void HienThiTaiKhoan(string tenDangNhap)
    {
        Label? nhanTaiKhoan = Controls.Find("TaiKhoanDangNhap", true).OfType<Label>().FirstOrDefault();
        if (nhanTaiKhoan is not null)
        {
            nhanTaiKhoan.Text = tenDangNhap + "\nQuản trị viên";
        }
    }

    public void ShowPage(string key)
    {
        UserControl page=key switch { "cakes"=>new UcQuanLyBanh(phienHienTai),"stock"=>new UcTonBanh(phienHienTai),"staff"=>new UcNhanVien(phienHienTai),"customers"=>new UcKhachHang(phienHienTai),"cod"=>new UcDoiSoat(phienHienTai),"reports"=>new UcBaoCao(phienHienTai),_=>new UcTongQuan(phienHienTai) };
        content.SuspendLayout();foreach(Control old in content.Controls.Cast<Control>().ToArray()){content.Controls.Remove(old);old.Dispose();}page.Dock=DockStyle.Fill;content.Controls.Add(page);content.ResumeLayout();
        foreach(var (id,button) in navigation){button.Selected=id==key;button.Invalidate();}
        breadcrumb.Text="Quản lý cửa hàng  /  "+(navigation.TryGetValue(key,out var selected)?selected.Text:"Tổng quan");
    }
}

internal sealed class NavButton : Button
{
    public bool Selected { get; set; }
    private readonly string kind;
    public NavButton(string text,string key){Text=text;kind=key;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;AccessibleName=text;DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e)
    {
        var color=Selected?Theme.Pink:Theme.Muted;e.Graphics.Clear(Color.White);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        if (Selected)
        {
            using var khung = Theme.DuongBoGoc(new Rectangle(1, 1, Width - 3, Height - 3), 9);
            using var nen = new SolidBrush(Theme.Soft);
            e.Graphics.FillPath(nen, khung);
        }
        using var pen=new Pen(color,1.5f);var g=e.Graphics;
        if(kind=="overview"){foreach(var x in new[]{17,28})foreach(var y in new[]{14,25})g.DrawRectangle(pen,x,y,7,7);}
        else if(kind=="reports"){g.DrawLines(pen,new Point[] { new(17,13), new(17,32), new(36,32) });g.DrawLine(pen,23,28,23,22);g.DrawLine(pen,28,28,28,18);g.DrawLine(pen,33,28,33,14);}
        else if(kind is "staff" or "customers"){g.DrawEllipse(pen,22,12,8,8);g.DrawArc(pen,17,22,19,15,180,180);}
        else if(kind=="cod"){g.DrawRectangle(pen,16,15,21,16);g.DrawRectangle(pen,29,21,8,5);g.DrawLine(pen,18,12,34,12);}
        else if(kind=="cakes"){g.DrawRectangle(pen,16,22,21,11);g.DrawRectangle(pen,20,17,13,5);g.DrawLine(pen,26,12,26,17);}
        else{g.DrawRectangle(pen,17,16,20,17);g.DrawLine(pen,17,21,37,21);g.DrawLine(pen,27,16,27,33);}
        TextRenderer.DrawText(g,Text,Selected?Theme.Bold:Theme.Body,new Rectangle(48,0,Width-49,Height),color,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
        if (Focused && ShowFocusCues)
        {
            using var khungFocus = Theme.DuongBoGoc(new Rectangle(3, 3, Width - 7, Height - 7), 7);
            g.DrawPath(pen, khungFocus);
        }
    }
}
