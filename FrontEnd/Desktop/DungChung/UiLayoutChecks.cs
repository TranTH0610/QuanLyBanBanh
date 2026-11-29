using LoViSong.Desktop.Admin;

namespace LoViSong.Desktop.DungChung;

// Regression checks for the actual WinForms controls involved in reported clipping.
internal static class UiLayoutChecks
{
    public static void Run()
    {
        using var form=new FrmQuanLy
        {
            ShowInTaskbar=false,
            StartPosition=FormStartPosition.Manual,
            Location=new Point(-2400,-1400)
        };
        form.Show();
        foreach(var size in new[]{new Size(1120,740),new Size(1360,850),new Size(1600,900)})
        {
            form.ClientSize=size;
            form.ShowPage("customers");
            Application.DoEvents();
            var customers=Find<DataGridView>(form,"CustomerGrid");
            CheckHeaders(customers);
            if(customers.Rows.Count!=DesignData.Customers.Count)
                throw new InvalidOperationException("Customer rows were lost during layout.");
            foreach(DataGridViewRow row in customers.Rows)
            {
                CheckTextWidth(row.Cells[0]);
                CheckTextWidth(row.Cells[1]);
                int textHeight=customers.Font.Height*2+customers.DefaultCellStyle.Padding.Vertical;
                if(row.Height<textHeight)
                    throw new InvalidOperationException("Contact row clips its two lines.");
            }
            var search=Find<TextBox>(form,"CustomerSearch");
            search.Text="annhien@example.test";
            if(customers.Rows.Count!=1)
                throw new InvalidOperationException("Email lookup no longer finds the customer.");
            search.Clear();
            var filter=Find<ComboBox>(form,"CustomerStatusFilter");
            filter.SelectedIndex=2;
            if(customers.Rows.Count!=DesignData.Customers.Count(c=>!c.Active))
                throw new InvalidOperationException("Customer status filter is incorrect.");
            filter.SelectedIndex=0;

            form.ShowPage("reports");
            Application.DoEvents();
            var statuses=Find<DataGridView>(form,"OrderStatusGrid");
            if(statuses.Rows.Count!=8)
                throw new InvalidOperationException("A report status is missing.");
            if(size.Height>=800&&statuses.DisplayedRowCount(false)!=8)
                throw new InvalidOperationException("Report requires scrolling at normal desktop size.");
            var sales=Find<DataGridView>(form,"BestSellerGrid");
            CheckHeaders(statuses);
            CheckHeaders(sales);
            foreach(DataGridViewRow row in sales.Rows)CheckTextWidth(row.Cells[2]);
        }
        form.Close();
    }

    private static T Find<T>(Control root,string name) where T:Control
        =>root.Controls.Find(name,true).OfType<T>().Single();

    private static void CheckTextWidth(DataGridViewCell cell)
    {
        var style=cell.InheritedStyle;
        var font=style.Font??Theme.Body;
        foreach(var line in (cell.Value?.ToString()??"").Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries))
        {
            int width=TextRenderer.MeasureText(line,font,Size.Empty,TextFormatFlags.SingleLine).Width;
            if(width+style.Padding.Horizontal+4>cell.OwningColumn!.Width)
                throw new InvalidOperationException("Text does not fit the column: "+line);
        }
    }

    private static void CheckHeaders(DataGridView grid)
    {
        foreach(DataGridViewColumn column in grid.Columns)
        {
            if(string.IsNullOrEmpty(column.HeaderText))continue;
            var style=column.HeaderCell.InheritedStyle;
            int width=TextRenderer.MeasureText(column.HeaderText,style.Font??Theme.Body,Size.Empty,TextFormatFlags.SingleLine).Width;
            if(width+style.Padding.Horizontal+4>column.Width)
                throw new InvalidOperationException("Column heading is clipped: "+column.HeaderText);
        }
    }
}
