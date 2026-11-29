using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC15_QuanLyBanh;

internal sealed class UcTonBanh : DesignPage
{
    private readonly DataGridView grid=Theme.Grid("Tên bánh","Hiện có","Đang giữ","Khả dụng","Tình trạng");
    private readonly TextBox search=Theme.Search("Tìm bánh để nhập thêm hoặc kiểm kê...");
    public UcTonBanh() : base("Tồn bánh thành phẩm", "Khả dụng = hiện có − đang giữ. Không quản lý nguyên liệu sản xuất.")
    {
        Theme.ActionColumn(grid,"Điều chỉnh");Theme.PaintStatus(grid,4);search.Width=380;search.TextChanged+=(_,_)=>RefreshRows();
        var hint=Theme.Label("Không giảm tồn dưới lượng đã giữ cho đơn.",9,Theme.Muted);hint.Size=new Size(370,40);
        Body.Controls.Add(Theme.ListPanel(grid,Theme.Toolbar(search,hint)));
        grid.CellClick+=(_,e)=>
        {
            if(e.RowIndex<0||e.ColumnIndex!=5||grid.Rows[e.RowIndex].Tag is not CakeSample cake)return;
            using var dialog=new EditorDialog("Điều chỉnh tồn bánh",$"{cake.Name} · Hiện có {cake.Stock} · Đang giữ {cake.Reserved}",[new("change","Số lượng thay đổi (âm để giảm, dương để nhập)","",true),new("reason","Lý do điều chỉnh","",true,null,true)],values=>
            {
                if(!int.TryParse(values["change"],out var change))return "Số lượng phải là số nguyên trong giới hạn INT.";
                return DesignData.Adjust(cake,change,values["reason"]);
            });
            if(dialog.ShowDialog(this)==DialogResult.OK)RefreshRows();
        };
        RefreshRows();
    }
    private void RefreshRows(){grid.Rows.Clear();foreach(var p in DesignData.Cakes.Where(p=>p.Name.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))){int row=grid.Rows.Add(p.Name,p.Stock,p.Reserved,p.Available,p.Available>0?"Còn bánh":"Hết hàng");grid.Rows[row].Tag=p;}}
}
