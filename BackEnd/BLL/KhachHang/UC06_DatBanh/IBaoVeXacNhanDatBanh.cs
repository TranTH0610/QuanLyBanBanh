namespace LoViSong.BLL.KhachHang.UC06_DatBanh;

/// <summary>Bảo vệ dữ liệu xem trước để trình duyệt không tự đổi giá, phí hoặc chủ yêu cầu.</summary>
public interface IBaoVeXacNhanDatBanh
{
    /// <summary>Ký nội dung xác nhận, không lưu thêm cột hoặc bảng.</summary>
    string Tao(string noiDung);
    /// <summary>Kiểm tra chữ ký và trả nội dung gốc; dữ liệu sửa bị từ chối.</summary>
    string Doc(string maXacNhan);
}
