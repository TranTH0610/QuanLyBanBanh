namespace LoViSong.Desktop.DungChung;

internal sealed record EditField(string Key,string Label,string Value="",bool Required=false,string[]? Options=null,bool Multiline=false,bool ReadOnly=false,bool Password=false);

internal sealed class EditorDialog : Form
{
    public EditorDialog(string title,string description,IEnumerable<EditField> fields,Func<Dictionary<string,string>,string?> submit)
    {
        Text=title;Font=Theme.Body;BackColor=Color.White;ForeColor=Theme.Ink;StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ShowInTaskbar=false;ClientSize=new Size(540,640);AutoScaleMode=AutoScaleMode.Dpi;
        var root=new TableLayoutPanel { Dock=DockStyle.Fill,Padding=new Padding(28),ColumnCount=1,RowCount=4 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,80));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,54));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
        var header=new Panel { Dock=DockStyle.Fill };var heading=Theme.Label(title,18,Theme.Ink,true);heading.Dock=DockStyle.Top;heading.Height=35;var sub=Theme.Label(description,9,Theme.Muted);sub.Dock=DockStyle.Fill;header.Controls.Add(sub);header.Controls.Add(heading);root.Controls.Add(header,0,0);
        var scroll=new Panel { Dock=DockStyle.Fill,AutoScroll=true };var form=new TableLayoutPanel { Dock=DockStyle.Top,ColumnCount=1,AutoSize=true,Padding=new Padding(0,0,16,0) };scroll.Controls.Add(form);root.Controls.Add(scroll,0,1);
        var controls=new Dictionary<string,Control>();var specs=fields.ToList();int row=0;
        ClientSize=new Size(540,Math.Clamp(238+specs.Sum(f=>30+(f.Multiline?100:49)),360,720));
        foreach(var f in specs)
        {
            var label=Theme.Label(f.Label+(f.Required?" *":""),9,Theme.Ink,true);label.Height=27;label.Dock=DockStyle.Fill;form.RowStyles.Add(new RowStyle(SizeType.Absolute,30));form.Controls.Add(label,0,row++);
            Control input;
            if(f.Options is not null)
            {
                var combo=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,Font=Theme.Body };combo.Items.AddRange(f.Options);combo.SelectedItem=f.Value;if(combo.SelectedIndex<0&&combo.Items.Count>0)combo.SelectedIndex=0;input=combo;
            }
            else input=new TextBox { Text=f.Value,Multiline=f.Multiline,ReadOnly=f.ReadOnly,UseSystemPasswordChar=f.Password&&!f.Multiline,Font=Theme.Body,ScrollBars=f.Multiline?ScrollBars.Vertical:ScrollBars.None,MaxLength=f.Multiline?500:300 };
            input.Dock=DockStyle.Fill;input.AccessibleName=f.Label;input.Margin=new Padding(0,0,0,12);controls[f.Key]=input;form.RowStyles.Add(new RowStyle(SizeType.Absolute,f.Multiline?100:49));form.Controls.Add(input,0,row++);
        }
        var error=Theme.Label("",9,Color.Firebrick);error.Dock=DockStyle.Fill;error.AccessibleRole=AccessibleRole.Alert;root.Controls.Add(error,0,2);
        var actions=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft };var ok=Theme.Button("Lưu thay đổi");var cancel=Theme.Button("Hủy",true);cancel.DialogResult=DialogResult.Cancel;actions.Controls.Add(ok);actions.Controls.Add(cancel);root.Controls.Add(actions,0,3);CancelButton=cancel;AcceptButton=ok;
        ok.Click+=(_,_)=>
        {
            var values=controls.ToDictionary(x=>x.Key,x=>x.Value.Text.Trim());
            foreach(var spec in specs.Where(f=>f.Required))if(string.IsNullOrWhiteSpace(values[spec.Key])){error.Text="Vui lòng nhập "+spec.Label.ToLower()+".";controls[spec.Key].Focus();return;}
            try{var message=submit(values);if(message is not null){error.Text=message;return;}DialogResult=DialogResult.OK;Close();}
            catch(Exception ex){error.Text=ex.Message;}
        };
        Controls.Add(root);
        Load += (_, _) => Theme.DinhDangONhap(this);
    }
}
