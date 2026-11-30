using Microsoft.Data.SqlClient;

namespace LoViSong.DAL;

/// <summary>
/// Tạo kết nối SQL Server cho các thao tác truy cập dữ liệu.
/// </summary>
public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    /// <summary>
    /// Lưu chuỗi kết nối được cung cấp từ cấu hình của API.
    /// </summary>
    public SqlConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException(
                "Chuỗi kết nối SQL Server không được để trống.",
                nameof(connectionString));
        }

        _connectionString = connectionString;
    }

    /// <summary>
    /// Tạo một kết nối chưa mở; bên gọi chịu trách nhiệm mở và giải phóng kết nối.
    /// </summary>
    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }
}
