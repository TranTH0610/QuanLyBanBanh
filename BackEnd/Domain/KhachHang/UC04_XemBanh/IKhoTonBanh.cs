namespace LoViSong.Domain;

/// <summary>Kho tồn dùng chung: đọc khả dụng và giữ lượng trong transaction đặt đơn.</summary>
public interface IKhoTonBanh
{
    /// <summary>Giảm hiện có và đang giữ trong cùng transaction giao thành công.</summary>
    void ChotSoLuongBan(int maBanh, int soLuong);

    /// <summary>Giải phóng lượng giữ trong giao dịch; báo lỗi nếu dữ liệu không đủ lượng để hoàn.</summary>
    void HoanSoLuong(int maBanh, int soLuong);

    /// <summary>Đọc tồn của các bánh trong danh sách bằng một truy vấn.</summary>
    Dictionary<int, TonBanh> LayTheoCacBanh(List<int> cacMaBanh);

    /// <summary>Giữ lượng khả dụng bằng cập nhật có điều kiện trong transaction đặt đơn.</summary>
    bool GiuSoLuong(int maBanh, int soLuong);
}
