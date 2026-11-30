namespace LoViSong.Domain;

/// <summary>Hợp đồng đọc bánh dùng chung, không sao chép theo tác nhân hoặc UC.</summary>
public interface IKhoBanh
{
    /// <summary>Đọc danh sách quản lý, gồm cả bánh tạm ngừng.</summary>
    List<Banh> LayQuanLy(string tuKhoa);

    /// <summary>Kiểm tra tên trùng trên mọi trạng thái kinh doanh.</summary>
    bool KiemTraTrungTen(string tenBanh);

    /// <summary>Tạo bánh trong giao dịch khởi tạo tồn, trả mã tự sinh.</summary>
    int TaoBanh(Banh banh);

    /// <summary>Sửa thông tin hiện hành, không cập nhật chi tiết đơn cũ.</summary>
    void CapNhatThongTin(Banh banh);

    /// <summary>Ghi trạng thái kinh doanh của bánh đang được khóa trong giao dịch.</summary>
    void DoiTrangThaiBan(int maBanh, string trangThaiMoi);

    /// <summary>Lấy bánh đang kinh doanh trong danh mục hoạt động.</summary>
    List<Banh> LayDangBan();

    /// <summary>Tìm thông tin bánh theo khóa chính.</summary>
    Banh? TimTheoMa(int maBanh);

    /// <summary>Truy vấn bánh công khai theo từ khóa nguyên văn và mã danh mục tùy chọn.</summary>
    List<Banh> TimKiem(string tuKhoa, int? maDanhMuc);
}
