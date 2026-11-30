namespace LoViSong.Domain;

/// <summary>Kho phiếu thu dùng chung với đối soát/báo cáo, không tạo thêm doanh thu khi bàn giao.</summary>
public interface IKhoPhieuThuCOD
{
    /// <summary>Đọc phiếu thu hợp lệ của đơn hoàn thành trong khoảng thời điểm thu.</summary>
    List<PhieuThuCOD> LayTheoKhoangNgay(DateTime tuNgay, DateTime denNgay);

    /// <summary>Đọc phiếu thu theo định danh cho bàn giao/đối soát.</summary>
    PhieuThuCOD? TimTheoMa(int maPhieuThu);

    /// <summary>Tìm phiếu thu đã ghi cho lần giao.</summary>
    PhieuThuCOD? TimTheoLanGiao(int maLanGiao);

    /// <summary>Đọc tổng hợp lệ khi lần giao đã thành công, đúng người và chưa có phiếu thu trên đơn.</summary>
    decimal? LayTongCODCanThu(int maLanGiao, int maNguoiGiao);

    /// <summary>Thêm phiếu thu có điều kiện và trả ID, không thu lần thứ hai trên cùng đơn.</summary>
    int TaoPhieuThu(PhieuThuCOD phieuThu);
}
