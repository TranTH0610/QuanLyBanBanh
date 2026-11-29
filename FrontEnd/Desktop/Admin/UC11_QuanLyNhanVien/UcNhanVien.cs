using System.Text.RegularExpressions;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.Admin.UC11_QuanLyNhanVien;

internal sealed class UcNhanVien : DesignPage
{
    private readonly DataGridView grid=Theme.Grid("Nhân viên","Số điện thoại","Tên đăng nhập","Vai trò","Trạng thái");
    private readonly TextBox search=Theme.Search("Tìm tên, số điện thoại hoặc tài khoản...");
    public UcNhanVien() : base("Đội ngũ LÒ VI SÓNG", "Hồ sơ và tài khoản làm việc. Không gồm chấm công, tuyển dụng hoặc tính lương.")
    {
        Theme.ActionColumn(grid,"Cập nhật");Theme.ActionColumn(grid,"Khóa / Mở");Theme.PaintStatus(grid,4);search.TextChanged+=(_,_)=>RefreshRows();
        grid.Columns[0].MinimumWidth=180;grid.Columns[1].MinimumWidth=130;grid.Columns[2].MinimumWidth=145;grid.Columns[3].MinimumWidth=185;grid.Columns[4].MinimumWidth=110;
        var add=Theme.Button("+ Thêm nhân viên");add.Width=180;add.Click+=(_,_)=>Edit(null);
        Body.Controls.Add(Theme.ListPanel(grid,Theme.Toolbar(search,add)));
        grid.CellClick+=(_,e)=>{if(e.RowIndex<0||grid.Rows[e.RowIndex].Tag is not PersonSample p)return;if(e.ColumnIndex==5)Edit(p);else if(e.ColumnIndex==6&&MessageBox.Show(this,$"{(p.Active?"Khóa":"Mở")} tài khoản {p.Name}?\nLịch sử xử lý đơn và COD được giữ nguyên.","Xác nhận",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){p.Active=!p.Active;DesignData.Log((p.Active?"Mở":"Khóa")+" tài khoản "+p.Name);RefreshRows();}};
        RefreshRows();
    }
    private void RefreshRows(){grid.Rows.Clear();foreach(var p in DesignData.Employees.Where(p=>(p.Name+p.Phone+p.Username).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))){int row=grid.Rows.Add(p.Name,p.Phone,p.Username,p.Role=="GIAO_HANG"?"Người giao hàng":"Nhân viên cửa hàng",p.Active?"Hoạt động":"Đã khóa");grid.Rows[row].Tag=p;}}
    private void Edit(PersonSample? person)
    {
        var fields=new List<EditField> { new("name","Họ và tên",person?.Name??"",true),new("phone","Số điện thoại",person?.Phone??"",true),new("username","Tên đăng nhập",person?.Username??"",true),new("role","Vai trò",person?.Role=="GIAO_HANG"?"Người giao hàng":"Nhân viên cửa hàng",true,["Nhân viên cửa hàng","Người giao hàng"]) };
        if(person is null)fields.Add(new("password","Mật khẩu khởi tạo (chỉ minh họa)","",true,Password:true));
        using var dialog=new EditorDialog(person is null?"Tạo tài khoản nhân viên":"Cập nhật nhân viên","Mật khẩu mẫu không được lưu; chưa có xác thực thật.",fields,values=>
        {
            if(person is null&&values["password"].Length<8)return "Mật khẩu mẫu cần tối thiểu 8 ký tự.";
            if(values["name"].Length>100||values["username"].Length>50)return "Tên tối đa 100 ký tự; tên đăng nhập tối đa 50 ký tự.";
            if(!Regex.IsMatch(values["phone"],@"^[0-9+ ]{9,15}$"))return "Số điện thoại chưa hợp lệ.";
            if(DesignData.Employees.Any(p=>p.Id!=person?.Id&&(p.Phone==values["phone"]||p.Username.Equals(values["username"],StringComparison.OrdinalIgnoreCase))))return "Số điện thoại hoặc tên đăng nhập đã tồn tại.";
            var p=person??new PersonSample { Id=DesignData.Employees.Max(x=>x.Id)+1 };p.Name=values["name"];p.Phone=values["phone"];p.Username=values["username"];p.Role=values["role"]=="Người giao hàng"?"GIAO_HANG":"NHAN_VIEN";if(person is null)DesignData.Employees.Add(p);DesignData.Log("Lưu hồ sơ "+p.Name);return null;
        });
        if(dialog.ShowDialog(this)==DialogResult.OK)RefreshRows();
    }
}
