using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC14_QuanLyKhachHang;

internal sealed class UcKhachHang : DesignPage
{
    private readonly DataGridView grid=Theme.Grid("Khách hàng","Liên hệ","Số đơn","Trạng thái");
    private readonly Panel summary=new() { Dock=DockStyle.Fill };
    private readonly TextBox search=Theme.Search("Tìm tên, số điện thoại hoặc email...");
    private readonly ComboBox statusFilter=new()
    {
        DropDownStyle=ComboBoxStyle.DropDownList,
        Width=165,
        AccessibleName="Lọc trạng thái tài khoản khách hàng"
    };

    public UcKhachHang() : base("Khách hàng của Lò", "Thông tin liên hệ, lịch sử mua bánh và trạng thái tài khoản.")
    {
        grid.Name="CustomerGrid";
        search.Name="CustomerSearch";
        statusFilter.Name="CustomerStatusFilter";
        Theme.ActionColumn(grid,"Xem hồ sơ");
        Theme.ActionColumn(grid,"Khóa / Mở");
        Theme.PaintStatus(grid,3);
        // Content determines column widths. Smaller windows can scroll horizontally.
        grid.Columns[0].MinimumWidth=200;
        grid.Columns[0].FillWeight=110;
        grid.Columns[1].MinimumWidth=240;
        grid.Columns[1].FillWeight=150;
        grid.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;
        grid.Columns[2].Width=86;
        grid.Columns[2].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
        grid.Columns[3].AutoSizeMode=DataGridViewAutoSizeColumnMode.None;
        grid.Columns[3].Width=120;
        grid.Columns[4].Width=108;
        grid.Columns[4].MinimumWidth=108;
        grid.Columns[5].Width=104;
        grid.Columns[5].MinimumWidth=104;
        grid.RowTemplate.Height=70;
        grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
        grid.DefaultCellStyle.Padding=new Padding(12,10,12,10);
        grid.ShowCellToolTips=true;

        search.Width=330;
        statusFilter.Items.AddRange(["Tất cả trạng thái","Hoạt động","Đã khóa"]);
        statusFilter.SelectedIndex=0;
        search.TextChanged+=(_,_)=>RefreshRows();
        statusFilter.SelectedIndexChanged+=(_,_)=>RefreshRows();
        var find=Theme.Button("Tìm khách",true);
        find.Width=115;
        find.Click+=(_,_)=>RefreshRows();
        var toolbar=Theme.Toolbar(search,statusFilter,find);
        search.Margin=new Padding(0,5,14,0);
        statusFilter.Margin=new Padding(0,5,14,0);

        Body.Controls.Add(Theme.Vertical((summary,150),(Theme.ListPanel(grid,toolbar),-1)));

        grid.CellClick+=(_,e)=>
        {
            if(e.RowIndex<0||grid.Rows[e.RowIndex].Tag is not PersonSample person)return;
            if(e.ColumnIndex==4){ShowProfile(person);return;}
            if(e.ColumnIndex!=5)return;
            if(!person.Active)
            {
                if(MessageBox.Show(this,"Mở lại tài khoản "+person.Name+"?","Xác nhận",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
                {
                    person.Active=true;
                    DesignData.Log("Mở tài khoản khách "+person.Name);
                    RefreshRows();
                }
                return;
            }
            using var dialog=new EditorDialog("Khóa tài khoản khách hàng",person.Name+" · Lịch sử đặt bánh được giữ nguyên.",
                [new("reason","Lý do khóa","",true,null,true)],values=>
                {
                    person.Active=false;
                    DesignData.Log("Khóa khách "+person.Name+": "+values["reason"]);
                    RefreshRows();
                    return null;
                });
            dialog.ShowDialog(this);
        };
        RefreshRows();
    }

    private void RefreshRows()
    {
        RefreshSummary();
        grid.Rows.Clear();
        var query=search.Text.Trim();
        foreach(var person in DesignData.Customers.Where(p=>
            (p.Name+p.Phone+p.Email).Contains(query,StringComparison.OrdinalIgnoreCase)
            &&(statusFilter.SelectedIndex==0||statusFilter.SelectedIndex==1&&p.Active||statusFilter.SelectedIndex==2&&!p.Active)))
        {
            var email=string.IsNullOrEmpty(person.Email)?"Chưa có email":person.Email;
            int row=grid.Rows.Add(person.Name,person.Phone+Environment.NewLine+email,
                DesignData.Orders.Count(o=>o.Customer==person.Name),person.Active?"Hoạt động":"Đã khóa");
            grid.Rows[row].Tag=person;
            grid.Rows[row].Cells[0].Style.Font=Theme.Bold;
            grid.Rows[row].Cells[0].ToolTipText=person.Name;
            grid.Rows[row].Cells[1].ToolTipText=person.Phone+Environment.NewLine+email;
        }
        grid.ClearSelection();
    }

    private void RefreshSummary()
    {
        foreach(Control control in summary.Controls.Cast<Control>().ToArray())
        {
            summary.Controls.Remove(control);
            control.Dispose();
        }
        var stats=Theme.Stats(
            ("Khách hàng",DesignData.Customers.Count.ToString(),"Hồ sơ được lưu tại cửa hàng"),
            ("Đang hoạt động",DesignData.Customers.Count(p=>p.Active).ToString(),"Tài khoản có thể sử dụng"),
            ("Đã khóa",DesignData.Customers.Count(p=>!p.Active).ToString(),"Lịch sử mua hàng được giữ lại"));
        stats.Dock=DockStyle.Fill;
        summary.Controls.Add(stats);
    }
    private void ShowProfile(PersonSample person)
    {
        using var dialog=new Form
        {
            Text="Hồ sơ khách hàng",StartPosition=FormStartPosition.CenterParent,
            Size=new Size(830,540),MinimumSize=new Size(750,480),Font=Theme.Body,
            BackColor=Color.White,Padding=new Padding(24),MinimizeBox=false,MaximizeBox=false
        };
        var title=Theme.Label(person.Name+"\n"+person.Phone+" · "+(string.IsNullOrEmpty(person.Email)?"Chưa có email":person.Email),13,Theme.Ink,true);
        title.Dock=DockStyle.Top;
        title.Height=90;
        var history=Theme.Grid("Mã đơn","Ngày đặt","Tổng COD","Trạng thái");
        foreach(var o in DesignData.Orders.Where(o=>o.Customer==person.Name))
            history.Rows.Add(o.Code,o.CreatedAt.ToString("dd/MM/yyyy"),DesignData.Money(o.Amount),o.Status);
        dialog.Controls.Add(history);
        dialog.Controls.Add(title);
        dialog.ShowDialog(this);
    }
}