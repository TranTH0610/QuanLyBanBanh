namespace LoViSong.Domain;

/// <summary>Kho nhật ký quản trị dùng chung, chỉ lưu nội dung nghiệp vụ, không chứa mật khẩu/token.</summary>
public interface IKhoNhatKyQuanTri
{
    /// <summary>Ghi trong cùng transaction với thay đổi của Admin.</summary>
    void GhiNhatKy(NhatKyQuanTri nhatKy);

    /// <summary>Đọc nhật ký đúng một khoản đối soát để khôi phục thông tin bàn giao gốc và hiển thị lịch sử.</summary>
    List<NhatKyQuanTri> LayLichSuDoiSoat(int maDoiSoat);
}
