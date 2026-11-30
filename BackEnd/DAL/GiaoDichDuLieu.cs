using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL;

/// <summary>Chia sẻ kết nối và giao dịch cho các kho trong cùng phạm vi yêu cầu.</summary>
public sealed class GiaoDichDuLieu : IGiaoDichDuLieu
{
    private readonly SqlConnectionFactory _boTaoKetNoi;
    private SqlConnection? _ketNoi;
    private SqlTransaction? _giaoDich;

    /// <summary>Cho kho đọc biết cần dùng kết nối giao dịch hiện tại để không tự chặn bởi khóa của mình.</summary>
    public bool DangThucHien
    {
        get
        {
            return _giaoDich is not null;
        }
    }

    /// <summary>Nhận bộ tạo kết nối; chỉ mở kết nối khi nghiệp vụ bắt đầu ghi.</summary>
    public GiaoDichDuLieu(SqlConnectionFactory boTaoKetNoi)
    {
        _boTaoKetNoi = boTaoKetNoi;
    }

    /// <summary>Commit khi toàn bộ thao tác thành công; lỗi được chuyển ra sau khi tự hoàn tác.</summary>
    public T ThucHien<T>(Func<T> thaoTac)
    {
        if (_giaoDich is not null)
        {
            throw new InvalidOperationException("Không mở giao dịch lồng nhau.");
        }

        using SqlConnection ketNoi = _boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlTransaction giaoDich = ketNoi.BeginTransaction();
        _ketNoi = ketNoi;
        _giaoDich = giaoDich;

        try
        {
            T ketQua = thaoTac();
            giaoDich.Commit();
            return ketQua;
        }
        finally
        {
            // Dispose của giao dịch chưa commit sẽ rollback cả tài khoản và hồ sơ.
            _giaoDich = null;
            _ketNoi = null;
        }
    }

    /// <summary>Tạo lệnh dùng đúng giao dịch; cấm ghi rời rạc ngoài giao dịch nghiệp vụ.</summary>
    public SqlCommand TaoLenhGhi(string cauLenh)
    {
        if (_ketNoi is null || _giaoDich is null)
        {
            throw new InvalidOperationException("Thao tác ghi cần nằm trong giao dịch nghiệp vụ.");
        }

        return new SqlCommand(cauLenh, _ketNoi, _giaoDich);
    }
}
