using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin;

internal sealed class UcTongQuan : DesignPage
{
    public UcTongQuan() : base("Một ngày ngọt ngào tại LÒ VI SÓNG", "Tổng quan cửa hàng · Chỉ tính doanh thu từ đơn hoàn thành có phiếu thu COD.")
    {
        var revenue=DesignData.Receipts.Sum(r=>r.Amount);
        var stats=Theme.Stats(("Doanh thu thực thu",DesignData.Money(revenue),"Đơn hoàn thành đã có phiếu thu"),("Đơn hàng",DesignData.Orders.Count.ToString(),"Tổng số đơn trong bản thiết kế"),("Đơn hoàn thành","2","Đã giao bánh, thu đủ tiền mặt"),("Bánh khả dụng",DesignData.Cakes.Where(p=>p.Active).Sum(p=>p.Available).ToString(),"Theo sản phẩm đang kinh doanh"));
        var middle=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,BackColor=Theme.Background };middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));
        var chartCard=new RoundedPanel { Dock=DockStyle.Fill,Padding=new Padding(20),Margin=new Padding(0,0,10,0) };var chartTitle=Theme.Label("Doanh thu COD · 7 ngày gần nhất",12,Theme.Ink,true);chartTitle.Dock=DockStyle.Top;chartTitle.Height=35;var chart=new RevenueChart { Dock=DockStyle.Fill };chartCard.Controls.Add(chart);chartCard.Controls.Add(chartTitle);middle.Controls.Add(chartCard,0,0);
        var favorites=new RoundedPanel { Dock=DockStyle.Fill,Padding=new Padding(20),Margin=new Padding(10,0,0,0) };var favTitle=Theme.Label("Bánh được yêu thích",12,Theme.Ink,true);favTitle.Dock=DockStyle.Top;favTitle.Height=35;var favBody=Theme.Label("01   Strawberry Cloud\n       1 bánh · 285.000 ₫\n\n02   Chocolate Celebration\n       1 bánh · 395.000 ₫",10,Theme.Muted);favBody.Dock=DockStyle.Fill;favorites.Controls.Add(favBody);favorites.Controls.Add(favTitle);middle.Controls.Add(favorites,1,0);
        var grid=Theme.Grid("Mã đơn","Khách hàng","Tổng COD","Trạng thái");foreach(var o in DesignData.Orders.Take(5))grid.Rows.Add(o.Code,o.Customer,DesignData.Money(o.Amount),o.Status);Theme.PaintStatus(grid,3);
        Body.Controls.Add(Theme.Vertical((stats,150),(middle,250),(Theme.ListPanel(grid),-1)));
    }
}

internal sealed class RevenueChart : Control
{
    public RevenueChart(){DoubleBuffered=true;BackColor=Color.White;AccessibleName="COD thực thu 7 ngày: 420.000 đồng cách đây hai ngày; 310.000 đồng hôm qua; các ngày khác 0 đồng.";}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var g=e.Graphics;var area=new Rectangle(20,15,Math.Max(100,Width-35),Math.Max(50,Height-60));decimal max=420000;
        using var line=new Pen(Theme.Line);using var fill=new SolidBrush(Color.FromArgb(230,166,188));using var text=new SolidBrush(Theme.Muted);using var small=new Font("Segoe UI",8);
        for(int i=0;i<3;i++){int y=area.Top+area.Height*i/2;g.DrawLine(line,area.Left,y,area.Right,y);}
        for(int i=0;i<7;i++)
        {
            var d=DateTime.Today.AddDays(i-6);decimal amount=DesignData.Receipts.Where(r=>r.CollectedAt.Date==d).Sum(r=>r.Amount);int width=area.Width/7;int bar=(int)(amount/max*(area.Height-25));int x=area.Left+i*width+width/2-14;
            if(bar>0)g.FillRectangle(fill,x,area.Bottom-bar,28,bar);
            g.DrawString(d.ToString("dd/MM"),small,text,x-4,area.Bottom+10);
            if(bar>0)g.DrawString((amount/1000).ToString("0")+"k",small,text,x-2,area.Bottom-bar-20);
        }
    }
}
