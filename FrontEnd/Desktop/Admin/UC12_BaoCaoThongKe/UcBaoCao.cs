using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC12_BaoCaoThongKe;

internal sealed class UcBaoCao : DesignPage
{
    private readonly DateTimePicker from=new() { Name="ReportFrom",Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy",Width=155,Value=DateTime.Today.AddDays(-6),AccessibleName="Từ ngày" };
    private readonly DateTimePicker to=new() { Name="ReportTo",Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy",Width=155,Value=DateTime.Today,AccessibleName="Đến ngày" };
    private readonly Panel report=new() { Dock=DockStyle.Fill };

    public UcBaoCao() : base("Báo cáo kinh doanh", "Theo dõi đơn hàng, tiền COD thực thu và những chiếc bánh bán chạy.")
    {
        var filters=new FlowLayoutPanel
        {
            Dock=DockStyle.Fill,WrapContents=false,BackColor=Theme.Background,
            Padding=Padding.Empty,Margin=Padding.Empty
        };
        filters.Controls.Add(DateField("Từ ngày",from));
        filters.Controls.Add(DateField("Đến ngày",to));
        var view=Theme.Button("Xem báo cáo");
        view.Name="ApplyReportFilter";
        view.Margin=new Padding(8,20,0,0);
        view.Click+=(_,_)=>RefreshReport();
        filters.Controls.Add(view);
        Body.Controls.Add(Theme.Vertical((filters,82),(report,-1)));
        RefreshReport();
    }

    private static Panel DateField(string text,DateTimePicker picker)
    {
        var field=new Panel { Size=new Size(175,58),Margin=new Padding(0,0,16,0) };
        var label=Theme.Label(text,9,Theme.Muted);
        label.SetBounds(0,0,175,20);
        picker.SetBounds(0,23,175,30);
        field.Controls.Add(label);
        field.Controls.Add(picker);
        return field;
    }

    private void RefreshReport()
    {
        if(from.Value.Date>to.Value.Date)
        {
            MessageBox.Show(this,"Ngày bắt đầu không được sau ngày kết thúc.","Khoảng ngày chưa hợp lệ",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        foreach(Control control in report.Controls.Cast<Control>().ToArray())
        {
            report.Controls.Remove(control);
            control.Dispose();
        }
        var receipts=DesignData.Receipts.Where(r=>r.CollectedAt.Date>=from.Value.Date&&r.CollectedAt.Date<=to.Value.Date).ToList();
        var orders=DesignData.Orders.Where(o=>o.CreatedAt.Date>=from.Value.Date&&o.CreatedAt.Date<=to.Value.Date).ToList();
        var completed=DesignData.Orders.Where(o=>receipts.Any(r=>r.OrderCode==o.Code)).ToList();
        var stats=Theme.Stats(
            ("Doanh thu thực thu",DesignData.Money(receipts.Sum(r=>r.Amount)),"Theo thời điểm xác nhận thu tiền"),
            ("Đơn tạo trong kỳ",orders.Count.ToString(),"Theo ngày tạo đơn"),
            ("Đơn đã thu COD",receipts.Count.ToString(),"Hoàn thành và có phiếu thu"),
            ("Bánh đã bán",completed.Sum(o=>o.Quantity).ToString(),"Không gồm đơn hủy hoặc thất bại"));
        var split=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=1 };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));

        var status=Theme.Grid("Trạng thái","Số đơn");
        status.Name="OrderStatusGrid";
        status.ColumnHeadersHeight=36;
        status.DefaultCellStyle.WrapMode=DataGridViewTriState.False;
        status.DefaultCellStyle.Padding=new Padding(10,2,10,2);
        status.Columns[1].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;
        status.Columns[1].Width=80;
        status.Columns[1].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        status.ScrollBars=ScrollBars.Vertical;
        foreach(var state in new[]{"Chờ xác nhận","Đã xác nhận","Đang chuẩn bị","Đang giao","Giao thất bại","Hoàn thành","Đã hủy","Đã từ chối"})
            status.Rows.Add(state,orders.Count(o=>o.Status==state));
        status.ClearSelection();
        status.SizeChanged+=(_,_)=>FitStatusRows(status);

        var rank=Theme.Grid("Bánh","Đã bán","Doanh số");
        rank.Name="BestSellerGrid";
        rank.ColumnHeadersHeight=36;
        rank.ColumnHeadersDefaultCellStyle.WrapMode=DataGridViewTriState.False;
        rank.Columns[0].MinimumWidth=150;
        rank.Columns[1].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;
        rank.Columns[1].Width=90;
        rank.Columns[1].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
        rank.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;
        rank.Columns[2].Width=145;
        rank.Columns[2].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        rank.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
        rank.RowTemplate.MinimumHeight=64;
        foreach(var group in completed.GroupBy(o=>o.CakeId).OrderByDescending(g=>g.Sum(o=>o.Quantity)))
        {
            var cake=DesignData.Cakes.First(p=>p.Id==group.Key);
            var row=rank.Rows.Add(cake.Name,group.Sum(o=>o.Quantity),DesignData.Money(group.Sum(o=>o.Amount-25000)));
            rank.Rows[row].Cells[0].ToolTipText=cake.Name;
        }
        rank.ClearSelection();

        var left=ReportCard("Đơn hàng theo trạng thái",status);
        left.Margin=new Padding(0,0,10,0);
        var right=ReportCard("Bánh bán chạy",rank);
        right.Margin=new Padding(10,0,0,0);
        split.Controls.Add(left,0,0);
        split.Controls.Add(right,1,0);
        report.Controls.Add(Theme.Vertical((stats,150),(split,-1)));
        FitStatusRows(status);
    }

    private static Control ReportCard(string title,DataGridView grid)
    {
        var card=new RoundedPanel { Dock=DockStyle.Fill,Padding=new Padding(16) };
        var layout=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,BackColor=Color.White };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var heading=Theme.Label(title,12,Theme.Ink,true);
        heading.Dock=DockStyle.Fill;
        layout.Controls.Add(heading,0,0);
        layout.Controls.Add(grid,0,1);
        card.Controls.Add(layout);
        return card;
    }

    private static void FitStatusRows(DataGridView grid)
    {
        if(grid.Rows.Count==0||grid.ClientSize.Height<=grid.ColumnHeadersHeight)return;
        int minimum=Math.Max(26,grid.Font.Height+8);
        int height=Math.Clamp((grid.ClientSize.Height-grid.ColumnHeadersHeight-3)/grid.Rows.Count,minimum,42);
        foreach(DataGridViewRow row in grid.Rows)row.Height=height;
    }
}
