namespace LoViSong.Domain;

/// <summary>Hợp đồng truy vấn danh mục cho các lớp nghiệp vụ dùng chung.</summary>
public interface IKhoDanhMucBanh
{
    /// <summary>Đọc danh mục theo mã.</summary>
    DanhMucBanh? TimTheoMa(int maDanhMuc);

    /// <summary>Đọc danh mục hoạt động một lần để ghép danh sách bánh, tránh truy vấn lặp mỗi bánh.</summary>
    List<DanhMucBanh> LayDangHoatDong();
}
