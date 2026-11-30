namespace LoViSong.Domain;

/// <summary>Kho đối soát dùng chung; không cập nhật đơn, tiền đã thu hoặc tồn.</summary>
public interface IKhoDoiSoatCOD
{
    /// <summary>Xác định hồ sơ nhân viên còn hoạt động theo tài khoản và đúng vai trò.</summary>
    int TimNhanVienTheoTaiKhoan(int maTaiKhoan, string vaiTro);

    /// <summary>Đọc ghi nhận theo phiếu thu.</summary>
    DoiSoatCOD? TimTheoPhieu(int maPhieuThu);

    /// <summary>Đọc số tiền thu của đơn hoàn thành hợp lệ.</summary>
    decimal? LaySoTienDaThu(int maPhieuThu);

    /// <summary>Thêm ghi nhận bàn giao duy nhất khi phiếu hợp lệ và người nhận đúng quyền.</summary>
    int GhiNhanBanGiao(DoiSoatCOD doiSoat);

    /// <summary>Chỉ thay kết quả/hướng xử lý/người/thời điểm, kiểm tra phiên bản thời gian tại lúc ghi.</summary>
    bool CapNhatKetQua(int maDoiSoat, string ketQua, string? huongXuLy, int maNguoiDoiSoat,
        DateTime thoiDiemDaDoc, DateTime thoiDiemMoi);

    /// <summary>Khóa đơn/phiếu/ghi nhận trong cùng giao dịch để chống bàn giao trùng hoặc ghi đè.</summary>
    void KhoaTheoPhieu(int maPhieuThu);

    /// <summary>Đọc tên hiển thị kèm khoản COD; đây là phép chiếu dữ liệu kỹ thuật.</summary>
    (string MaDon, string NguoiGiao)? LayThongTinPhieu(int maPhieuThu);

    /// <summary>Đọc tên nhân viên cho thông tin nhận bàn giao và người kiểm tra.</summary>
    string LayTenNhanVien(int maNhanVien);
}
