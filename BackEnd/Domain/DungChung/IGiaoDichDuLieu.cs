namespace LoViSong.Domain;

/// <summary>Hợp đồng dùng chung giúp nghiệp vụ nhiều bước được lưu hoặc hoàn tác toàn bộ.</summary>
public interface IGiaoDichDuLieu
{
    /// <summary>Thực hiện các thao tác trong một giao dịch và trả kết quả sau khi lưu thành công.</summary>
    T ThucHien<T>(Func<T> thaoTac);
}
