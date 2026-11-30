namespace LoViSong.Domain;

/// <summary>Kho nhật ký tồn dùng chung cho xử lý trả bánh và quản lý tồn.</summary>
public interface IKhoNhatKyTon
{
    /// <summary>Ghi biến động trong cùng giao dịch thay đổi tồn.</summary>
    void GhiBienDong(NhatKyTon nhatKy);
}
