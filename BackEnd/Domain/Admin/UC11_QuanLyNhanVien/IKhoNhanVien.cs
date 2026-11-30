namespace LoViSong.Domain;

/// <summary>Kho hồ sơ dùng chung cho quản lý nhân viên và phân công giao hàng.</summary>
public interface IKhoNhanVien
{
    /// <summary>Đọc danh sách theo trạng thái làm việc, rỗng là tất cả.</summary>
    List<NhanVien> LayDanhSach(string trangThai);

    /// <summary>Tạo hồ sơ gắn với tài khoản trong giao dịch hiện tại.</summary>
    int TaoHoSo(NhanVien nhanVien);

    /// <summary>Đọc và khóa hồ sơ khi có giao dịch cập nhật.</summary>
    NhanVien? TimTheoMa(int maNhanVien);

    /// <summary>Lưu các trường hồ sơ được phép sửa.</summary>
    bool CapNhatHoSo(NhanVien nhanVien);

    /// <summary>Kiểm tra lần giao đang thực hiện trước khi khóa hoặc đổi loại người giao.</summary>
    bool CoPhanCongDangGiao(int maNhanVien);
}
