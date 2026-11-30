using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;

namespace LoViSong.KiemThu.UC15_QuanLyBanh;

/// <summary>Gây lỗi sau INSERT nhật ký tồn để kiểm tra rollback trên SQL thật.</summary>
internal sealed class KhoNhatKyTonGayLoi : IKhoNhatKyTon
{
    private readonly KhoNhatKyTon khoThat;

    /// <summary>Dùng đúng kết nối giao dịch của thao tác cần kiểm tra.</summary>
    public KhoNhatKyTonGayLoi(GiaoDichDuLieu giaoDich)
    {
        khoThat = new(giaoDich);
    }

    /// <summary>Ghi thật rồi gây lỗi, không thay database hoặc thêm trigger.</summary>
    public void GhiBienDong(NhatKyTon nhatKy)
    {
        khoThat.GhiBienDong(nhatKy);
        throw new InvalidOperationException("Lỗi sau nhật ký tồn UC-15.");
    }
}
