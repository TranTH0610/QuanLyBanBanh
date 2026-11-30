using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC13_QuanLyDonHang;

/// <summary>Chèn lỗi sau INSERT thật để xác minh transaction đơn/phân công/tồn.</summary>
internal sealed class KhoXuLyGayLoi : IKhoLichSuDon, IKhoNhatKyTon
{
    private readonly KhoLichSuDon lichSu;
    private readonly KhoNhatKyTon nhatKyTon;
    public bool LoiSauLichSu { get; set; }
    public int LoiSauSoNhatKyTon { get; set; }
    private int soNhatKyTon;

    /// <summary>Dùng cùng kết nối giao dịch với nghiệp vụ thật.</summary>
    public KhoXuLyGayLoi(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDich)
    {
        lichSu = new(ketNoi, giaoDich);
        nhatKyTon = new(giaoDich);
    }

    /// <summary>Chuyển tiếp đọc lịch sử hiện tại.</summary>
    public List<LichSuDon> LayTheoDon(int maDon)
    {
        return lichSu.LayTheoDon(maDon);
    }

    /// <summary>Ghi lịch sử rồi báo lỗi theo trường hợp được chọn.</summary>
    public void GhiChuyenTrangThai(LichSuDon dong)
    {
        lichSu.GhiChuyenTrangThai(dong);
        if (LoiSauLichSu) throw new InvalidOperationException("Lỗi thử sau ghi lịch sử.");
    }

    /// <summary>Ghi nhật ký tồn trước khi chèn lỗi để chứng minh hoàn tác phần đã ghi.</summary>
    public void GhiBienDong(NhatKyTon dong)
    {
        nhatKyTon.GhiBienDong(dong);
        soNhatKyTon++;
        if (soNhatKyTon == LoiSauSoNhatKyTon) throw new InvalidOperationException("Lỗi thử sau ghi nhật ký tồn.");
    }
}
