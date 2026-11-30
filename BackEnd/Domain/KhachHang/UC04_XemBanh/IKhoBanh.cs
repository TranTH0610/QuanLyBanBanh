namespace LoViSong.Domain;

/// <summary>Hợp đồng đọc bánh dùng chung, không sao chép theo tác nhân hoặc UC.</summary>
public interface IKhoBanh
{
    /// <summary>Lấy bánh đang kinh doanh trong danh mục hoạt động.</summary>
    List<Banh> LayDangBan();

    /// <summary>Tìm thông tin bánh theo khóa chính.</summary>
    Banh? TimTheoMa(int maBanh);

    /// <summary>Truy vấn bánh công khai theo từ khóa nguyên văn và mã danh mục tùy chọn.</summary>
    List<Banh> TimKiem(string tuKhoa, int? maDanhMuc);
}
