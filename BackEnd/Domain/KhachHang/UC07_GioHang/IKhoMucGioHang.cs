namespace LoViSong.Domain;

/// <summary>Hợp đồng đọc và sửa mục giỏ theo khóa ghép.</summary>
public interface IKhoMucGioHang
{
    /// <summary>Lấy danh sách mục của một giỏ.</summary>
    List<MucGioHang> LayTheoGio(int maGioHang);

    /// <summary>Tìm mục trong giỏ của chủ phiên.</summary>
    MucGioHang? TimMuc(int maGioHang, int maBanh);

    /// <summary>Cập nhật số lượng trong giao dịch đã khóa khách.</summary>
    void CapNhatSoLuong(int maGioHang, int maBanh, int soLuongMoi);
}
