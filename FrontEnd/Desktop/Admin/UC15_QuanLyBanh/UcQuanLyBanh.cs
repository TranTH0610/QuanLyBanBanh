using System.Globalization;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC15_QuanLyBanh;

internal sealed class UcQuanLyBanh : DesignPage
{
    private readonly DataGridView grid=Theme.Grid("Tên bánh","Danh mục","Đơn giá","Khả dụng","Trạng thái");
    private readonly TextBox search=Theme.Search("Tìm bánh theo tên...");
    public UcQuanLyBanh() : base("Những chiếc bánh của Lò", "Thêm, cập nhật hoặc tạm ngừng kinh doanh bánh.")
    {
        Theme.ActionColumn(grid,"Cập nhật");Theme.ActionColumn(grid,"Ngừng / Mở");Theme.PaintStatus(grid,4);
        var find=Theme.Button("Tìm bánh",true);find.Click+=(_,_)=>RefreshRows();search.TextChanged+=(_,_)=>RefreshRows();
        var add=Theme.Button("+ Thêm bánh mới");add.Width=170;add.Click+=(_,_)=>Edit(null);
        grid.CellClick+=(_,e)=>{if(e.RowIndex<0||grid.Rows[e.RowIndex].Tag is not CakeSample cake)return;if(e.ColumnIndex==5)Edit(cake);if(e.ColumnIndex==6&&MessageBox.Show(this,$"{(cake.Active?"Tạm ngừng":"Mở")} bán {cake.Name}?\nTên và giá trong đơn cũ được giữ nguyên.","Xác nhận",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){cake.Active=!cake.Active;DesignData.Log((cake.Active?"Mở bán ":"Ngừng bán ")+cake.Name);RefreshRows();}};
        Body.Controls.Add(Theme.ListPanel(grid,Theme.Toolbar(search,find,add)));RefreshRows();
    }
    private void RefreshRows()
    {
        grid.Rows.Clear();foreach(var p in DesignData.Cakes.Where(p=>p.Name.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))){int row=grid.Rows.Add(p.Name,p.Category,DesignData.Money(p.Price),p.Available,!p.Active?"Tạm ngừng":p.Available==0?"Hết hàng":"Đang bán");grid.Rows[row].Tag=p;}
    }
    private void Edit(CakeSample? cake)
    {
        var fields=new List<EditField> { new("name","Tên bánh",cake?.Name??"",true),new("category","Danh mục",cake?.Category??"Bánh kem",true,DesignData.Categories),new("price","Giá (đồng, không phân cách hàng nghìn)",cake?.Price.ToString("0.##",CultureInfo.InvariantCulture)??"45000",true),new("description","Mô tả",cake?.Description??"",false,null,true),new("active","Trạng thái bán",cake?.Active==false?"Tạm ngừng":"Đang bán",true,["Đang bán","Tạm ngừng"]) };
        if(cake is null)fields.Insert(3,new("stock","Số lượng ban đầu","0",true));
        fields.Add(new("image","Ảnh minh họa (thư viện mẫu)",cake?.ImageName??"strawberry",true,["strawberry","berry","celebration","cupcake","chocolate","croissant","dessert","bakery"]));
        using var dialog=new EditorDialog(cake is null?"Thêm bánh mới":"Cập nhật thông tin bánh","Giữ nguyên tên và đơn giá trong các đơn đã đặt.",fields,values=>
        {
            if(values["name"].Length>150)return "Tên bánh tối đa 150 ký tự.";
            if(DesignData.Cakes.Any(p=>p.Id!=cake?.Id&&p.Name.Equals(values["name"],StringComparison.OrdinalIgnoreCase)))return "Tên bánh đã tồn tại.";
            if(!decimal.TryParse(values["price"].Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var price)||price<=0||price>999999999999.99m)return "Đơn giá phải > 0 và nằm trong giới hạn DECIMAL(14,2).";
            int stock=0;if(cake is null&&(!int.TryParse(values["stock"],out stock)||stock<0))return "Tồn ban đầu phải là số nguyên không âm.";
            var p=cake??new CakeSample { Id=DesignData.Cakes.Max(x=>x.Id)+1,Stock=stock };
            p.Name=values["name"];p.Category=values["category"];p.Price=decimal.Round(price,2);p.Description=values["description"];p.Active=values["active"]=="Đang bán";p.ImageName=values["image"];
            if(cake is null)DesignData.Cakes.Add(p);DesignData.Log((cake is null?"Thêm bánh ":"Cập nhật bánh ")+p.Name);return null;
        });
        if(dialog.ShowDialog(this)==DialogResult.OK)RefreshRows();
    }
}
