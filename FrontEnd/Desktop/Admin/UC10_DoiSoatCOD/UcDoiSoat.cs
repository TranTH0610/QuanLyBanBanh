using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC10_DoiSoatCOD;

internal sealed class UcDoiSoat : DesignPage
{
    private readonly DataGridView grid=Theme.Grid("Mã đơn","Người giao","COD đã thu","Cửa hàng nhận","Kết quả");
    private readonly ComboBox filter=new() { DropDownStyle=ComboBoxStyle.DropDownList,Width=240,AccessibleName="Lọc khoản COD" };
    private readonly TextBox search=Theme.Search("Tìm mã đơn hoặc người giao hàng...");
    public UcDoiSoat() : base("Đối soát tiền COD", "Kiểm tra chênh lệch; không tạo thêm doanh thu hoặc sửa số đã thu.")
    {
        Theme.ActionColumn(grid,"Kiểm tra");Theme.PaintStatus(grid,4);filter.Items.AddRange(["Tất cả khoản COD","Chưa bàn giao","Có chênh lệch"]);filter.SelectedIndex=0;filter.SelectedIndexChanged+=(_,_)=>RefreshRows();
        search.TextChanged+=(_,_)=>RefreshRows();Body.Controls.Add(Theme.ListPanel(grid,Theme.Toolbar(filter,search)));
        grid.CellClick+=(_,e)=>
        {
            if(e.RowIndex<0||e.ColumnIndex!=5||grid.Rows[e.RowIndex].Tag is not ReceiptSample r)return;
            if(r.Handed is null){MessageBox.Show(this,"Khoản này chưa được nhân viên ghi nhận bàn giao. Quản lý chỉ kiểm tra sau khi có số thực nhận.","Chưa có bàn giao",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            var actual=r.Handed==r.Amount?"Đủ tiền":r.Handed<r.Amount?"Thiếu tiền":"Thừa tiền";
            using var dialog=new EditorDialog("Kiểm tra đối soát #"+r.OrderCode,$"Đã thu {DesignData.Money(r.Amount)} · Cửa hàng nhận {DesignData.Money(r.Handed.Value)}",[new("result","Kết quả kiểm tra",r.Result,false,[actual,"Đang xử lý"]),new("note","Hướng xử lý / ghi chú",r.Note,false,null,true)],values=>
            {
                if((r.Handed!=r.Amount||values["result"]=="Đang xử lý")&&string.IsNullOrWhiteSpace(values["note"]))return "Cần nhập hướng xử lý cho khoản chênh lệch hoặc đang xử lý.";
                r.Result=values["result"];r.Note=values["note"];DesignData.Log("Kiểm tra đối soát "+r.OrderCode+": "+r.Result);return null;
            });
            if(dialog.ShowDialog(this)==DialogResult.OK)RefreshRows();
        };
        RefreshRows();
    }
    private void RefreshRows(){grid.Rows.Clear();foreach(var r in DesignData.Receipts.Where(r=>(r.OrderCode+r.Driver).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)&&(filter.SelectedIndex==0||filter.SelectedIndex==1&&r.Handed is null||filter.SelectedIndex==2&&r.Handed is not null&&r.Handed!=r.Amount))){int row=grid.Rows.Add(r.OrderCode,r.Driver,DesignData.Money(r.Amount),r.Handed is null?"Chưa bàn giao":DesignData.Money(r.Handed.Value),string.IsNullOrEmpty(r.Result)?"Chưa bàn giao":r.Result);grid.Rows[row].Tag=r;}}
}
