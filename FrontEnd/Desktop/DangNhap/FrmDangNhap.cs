using LoViSong.Desktop.Admin;
using LoViSong.Desktop.DungChung;

namespace LoViSong.Desktop.DangNhap;

internal sealed class FrmDangNhap : Form
{
    public FrmDangNhap()
    {
        Text="LÒ VI SÓNG — Đăng nhập quản lý";Font=Theme.Body;BackColor=Color.White;StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(940,610);MinimumSize=new Size(900,640);AutoScaleMode=AutoScaleMode.Dpi;
        var root=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=2,RowCount=1 };root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,47));root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,53));
        var left=new Panel { Dock=DockStyle.Fill,BackColor=Theme.Soft,Padding=new Padding(30) };
        var title=Theme.Label("LÒ VI SÓNG",26,Theme.DarkPink,true);title.Dock=DockStyle.Top;title.Height=65;title.TextAlign=ContentAlignment.MiddleCenter;
        var caption=Theme.Label("Một chút ngọt ngào,\nmột ngày thật xinh.",20,Theme.DarkPink);caption.Dock=DockStyle.Bottom;caption.Height=100;caption.TextAlign=ContentAlignment.MiddleCenter;
        var picture=new PictureBox { Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Theme.Soft,AccessibleName="Bánh kem dâu tây" };
        var imagePath=Path.Combine(AppContext.BaseDirectory,"Resources","Images","strawberry.jpg");if(File.Exists(imagePath)){using var source=Image.FromFile(imagePath);picture.Image=new Bitmap(source);picture.Disposed+=(_,_)=>picture.Image?.Dispose();}
        left.Controls.Add(picture);left.Controls.Add(title);left.Controls.Add(caption);
        var right=new Panel { Dock=DockStyle.Fill,Padding=new Padding(48,50,42,35) };
        var form=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=10 };
        var eyebrow=Theme.Label("KHÔNG GIAN QUẢN LÝ",9,Theme.Pink,true);form.Controls.Add(eyebrow,0,0);form.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
        var heading=Theme.Label("Chào bạn, Lò đây!",23,Theme.Ink,true);heading.Dock=DockStyle.Fill;form.Controls.Add(heading,0,1);form.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
        var subtitle=Theme.Label("Ghé góc quản lý để bắt đầu một ngày\nlàm việc thật ngọt ngào.",10,Theme.Muted);subtitle.Dock=DockStyle.Fill;form.Controls.Add(subtitle,0,2);form.RowStyles.Add(new RowStyle(SizeType.Absolute,65));
        form.Controls.Add(Theme.Label("Tên đăng nhập",9,Theme.Ink,true),0,3);form.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
        var username=new TextBox { Dock=DockStyle.Fill,PlaceholderText="Tài khoản quản lý",Font=Theme.Body,AccessibleName="Tên đăng nhập" };form.Controls.Add(username,0,4);form.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
        form.Controls.Add(Theme.Label("Mật khẩu",9,Theme.Ink,true),0,5);form.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
        var password=new TextBox { Dock=DockStyle.Fill,UseSystemPasswordChar=true,Font=Theme.Body,AccessibleName="Mật khẩu" };form.Controls.Add(password,0,6);form.RowStyles.Add(new RowStyle(SizeType.Absolute,50));
        var button=Theme.Button("Xem giao diện quản lý mẫu");button.Dock=DockStyle.Fill;form.Controls.Add(button,0,7);form.RowStyles.Add(new RowStyle(SizeType.Absolute,45));
        var notice=Theme.Label("Bản thiết kế Windows Forms. Chưa xác thực\ntài khoản thật; thông tin nhập không được lưu.",9,Theme.Muted);notice.Dock=DockStyle.Fill;form.Controls.Add(notice,0,8);form.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        button.Click+=(_,_)=>{password.Clear();Hide();using var main=new FrmQuanLy();main.ShowDialog();Close();};AcceptButton=button;right.Controls.Add(form);root.Controls.Add(left,0,0);root.Controls.Add(right,1,0);Controls.Add(root);
    }
}
