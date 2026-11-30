using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC11_QuanLyNhanVien;

/// <summary>Chỉ chèn lỗi sau khi SQL đã INSERT nhật ký để kiểm tra rollback.</summary>
internal sealed class KhoNhatKyGayLoi : IKhoNhatKyQuanTri
{
    private readonly KhoNhatKyQuanTri khoThat;

    /// <summary>Dùng cùng kết nối/giao dịch thật với hồ sơ và tài khoản.</summary>
    public KhoNhatKyGayLoi(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDich)
    {
        khoThat = new KhoNhatKyQuanTri(ketNoi, giaoDich);
    }

    /// <summary>Ghi thật trước khi báo lỗi giả lập.</summary>
    public void GhiNhatKy(NhatKyQuanTri nhatKy)
    {
        khoThat.GhiNhatKy(nhatKy);
        throw new InvalidOperationException("Lỗi kiểm tra sau nhật ký.");
    }

    /// <summary>Chuyển tiếp đọc để giữ hợp đồng kho đang dùng chung.</summary>
    public List<NhatKyQuanTri> LayLichSuDoiSoat(int maDoiSoat)
    {
        return khoThat.LayLichSuDoiSoat(maDoiSoat);
    }
}
