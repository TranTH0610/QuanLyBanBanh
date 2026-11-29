using System.Globalization;

namespace LoViSong.Desktop.DungChung;

// Presentation fixtures only. These are NOT replacements for the 17 Domain classes.
// No SQL connection or production authentication is implemented in this UI prototype.
internal sealed class CakeSample
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public int Reserved { get; set; }
    public int Available => Stock - Reserved;
    public bool Active { get; set; } = true;
    public string ImageName { get; set; } = "strawberry";
    public string Description { get; set; } = "";
}

internal sealed class PersonSample
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Username { get; set; } = "";
    public string Role { get; set; } = "NHAN_VIEN";
    public bool Active { get; set; } = true;
}

internal sealed class ReceiptSample
{
    public string OrderCode { get; init; } = "";
    public string Driver { get; init; } = "Lê Gia Huy";
    public decimal Amount { get; init; }
    public decimal? Handed { get; set; }
    public string Result { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime CollectedAt { get; init; }
}

internal sealed record OrderSample(string Code, string Customer, decimal Amount, string Status, DateTime CreatedAt, int CakeId, int Quantity);

internal static class DesignData
{
    public static readonly string[] Categories = ["Bánh kem", "Bánh mousse", "Cupcake", "Bánh chocolate", "Bánh nướng"];
    public static readonly List<CakeSample> Cakes =
    [
        new() { Id=1, Name="Strawberry Cloud", Category="Bánh kem", Price=285000, Stock=18, Reserved=1, ImageName="strawberry", Description="Bánh kem dâu tây với cốt bông lan mềm và lớp kem nhẹ." },
        new() { Id=2, Name="Berry Garden Tart", Category="Bánh nướng", Price=325000, Stock=12, Reserved=1, ImageName="berry" },
        new() { Id=3, Name="Chocolate Celebration", Category="Bánh chocolate", Price=395000, Stock=9, Reserved=1, ImageName="celebration" },
        new() { Id=4, Name="Little Cloud Cupcake", Category="Cupcake", Price=45000, Stock=30, Reserved=4, ImageName="cupcake" },
        new() { Id=5, Name="Chocolate Daydream", Category="Bánh chocolate", Price=315000, Stock=14, Reserved=1, ImageName="chocolate" },
        new() { Id=6, Name="Butter Croissant", Category="Bánh nướng", Price=39000, Stock=24, Reserved=0, ImageName="croissant" },
        new() { Id=7, Name="Sweet Berry Cup", Category="Bánh mousse", Price=65000, Stock=16, Reserved=2, ImageName="dessert" },
        new() { Id=8, Name="Little Butter Bun", Category="Bánh nướng", Price=35000, Stock=0, Reserved=0, ImageName="bakery" }
    ];
    public static readonly List<PersonSample> Employees =
    [
        new() { Id=1, Name="Lê Gia Huy", Phone="0903456789", Username="giaohang01", Role="GIAO_HANG" },
        new() { Id=2, Name="Phạm Thu Hà", Phone="0904567890", Username="nhanvien01", Role="NHAN_VIEN" }
    ];
    public static readonly List<PersonSample> Customers =
    [
        new() { Id=1, Name="Nguyễn An Nhiên", Phone="0901234567", Email="annhien@example.test" },
        new() { Id=2, Name="Trần Minh Anh", Phone="0902345678" }
    ];
    public static readonly List<OrderSample> Orders =
    [
        new("LVS1024", "Nguyễn An Nhiên", 310000, "Chờ xác nhận", DateTime.Today, 1, 1),
        new("LVS1025", "Trần Minh Anh", 205000, "Chờ xác nhận", DateTime.Today, 4, 4),
        new("LVS1026", "Trần Minh Anh", 420000, "Đã xác nhận", DateTime.Today, 3, 1),
        new("LVS1027", "Nguyễn An Nhiên", 350000, "Đang chuẩn bị", DateTime.Today, 2, 1),
        new("LVS1028", "Nguyễn An Nhiên", 340000, "Đang giao", DateTime.Today, 5, 1),
        new("LVS1029", "Trần Minh Anh", 155000, "Giao thất bại", DateTime.Today, 7, 2),
        new("LVS1030", "Nguyễn An Nhiên", 310000, "Hoàn thành", DateTime.Today.AddDays(-1), 1, 1),
        new("LVS1031", "Trần Minh Anh", 420000, "Hoàn thành", DateTime.Today.AddDays(-2), 3, 1)
    ];
    public static readonly List<ReceiptSample> Receipts =
    [
        new() { OrderCode="LVS1030", Amount=310000, Handed=300000, Result="Thiếu tiền", Note="Chờ đối chiếu tiền bàn giao với người giao hàng.", CollectedAt=DateTime.Today.AddDays(-1) },
        new() { OrderCode="LVS1031", Amount=420000, Handed=null, CollectedAt=DateTime.Today.AddDays(-2) }
    ];
    public static readonly List<string> Audit = [];
    public static string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
    public static void Log(string text) => Audit.Insert(0, DateTime.Now.ToString("HH:mm") + "  ·  " + text);
    public static string? Adjust(CakeSample cake, int change, string reason)
    {
        if (change == 0) return "Số lượng thay đổi phải khác 0.";
        if (string.IsNullOrWhiteSpace(reason)) return "Cần nhập lý do điều chỉnh.";
        long stock = (long)cake.Stock + change;
        if (stock < cake.Reserved || stock > int.MaxValue) return "Tồn mới phải đủ lượng đang giữ và nằm trong giới hạn INT.";
        cake.Stock = (int)stock;
        Log($"Điều chỉnh tồn {cake.Name}: {change:+#;-#;0} · {reason}");
        return null;
    }
    public static void SelfTest()
    {
        var p = new CakeSample { Stock = 10, Reserved = 3 };
        if (Adjust(p,-8,"Kiểm kê") is null || p.Stock != 10) throw new Exception("Stock guard failed");
        if (Adjust(p,2,"") is null || p.Stock != 10) throw new Exception("Reason guard failed");
        if (Adjust(p,2,"Nhập thêm") is not null || p.Stock != 12 || p.Available != 9) throw new Exception("Stock update failed");
        if (Receipts.Sum(r=>r.Amount) != 730000) throw new Exception("Revenue fixture failed");
        var before = Receipts.Sum(r=>r.Amount);
        Receipts[0].Note = "Kiểm tra mẫu";
        if (Receipts.Sum(r=>r.Amount) != before) throw new Exception("Reconciliation changed revenue");
        using var form = new Admin.FrmQuanLy();
        foreach (var page in new[] { "overview", "cakes", "stock", "staff", "customers", "cod", "reports" }) form.ShowPage(page);
    }
}
