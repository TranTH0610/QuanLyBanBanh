namespace LoViSong.Domain;

/// <summary>Hợp đồng đọc tồn phục vụ hiển thị, không giữ hoặc thay đổi số lượng.</summary>
public interface IKhoTonBanh
{
    /// <summary>Đọc tồn của các bánh trong danh sách bằng một truy vấn.</summary>
    Dictionary<int, TonBanh> LayTheoCacBanh(List<int> cacMaBanh);
}
