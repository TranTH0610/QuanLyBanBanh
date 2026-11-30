namespace LoViSong.Domain;

/// <summary>Kho lịch sử dùng chung cho khách hàng, nhân viên và người giao.</summary>
public interface IKhoLichSuDon
{
    /// <summary>Đọc lịch sử theo thời gian và mã tăng dần.</summary>
    List<LichSuDon> LayTheoDon(int maDonHang);

    /// <summary>Ghi sự kiện trong cùng giao dịch đổi trạng thái và tồn.</summary>
    void GhiChuyenTrangThai(LichSuDon lichSu);
}
