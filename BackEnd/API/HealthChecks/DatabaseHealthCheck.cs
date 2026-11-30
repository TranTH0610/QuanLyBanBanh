using LoViSong.DAL;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace LoViSong.API.HealthChecks;

/// <summary>
/// Kiểm tra API có thể mở kết nối và thực thi truy vấn trong database đã cấu hình.
/// </summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly SqlConnectionFactory _connectionFactory;

    /// <summary>
    /// Nhận bộ tạo kết nối SQL Server từ hệ thống đăng ký dịch vụ.
    /// </summary>
    public DatabaseHealthCheck(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    /// <summary>
    /// Chạy SELECT 1 để kiểm tra kết nối; không đọc hoặc sửa dữ liệu nghiệp vụ.
    /// </summary>
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using SqlConnection connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(cancellationToken);

            await using SqlCommand command = connection.CreateCommand();
            command.CommandText = "SELECT 1;";
            command.CommandTimeout = 5;

            object? queryResult = await command.ExecuteScalarAsync(cancellationToken);

            if (queryResult is int value && value == 1)
            {
                return HealthCheckResult.Healthy("Kết nối SQL Server thành công.");
            }

            return HealthCheckResult.Unhealthy("Truy vấn kiểm tra không trả về kết quả hợp lệ.");
        }
        catch (Exception exception) when (
            exception is SqlException or InvalidOperationException or ArgumentException)
        {
            // Không đưa chuỗi kết nối hoặc thông tin đăng nhập vào phản hồi và log.
            return HealthCheckResult.Unhealthy("Không thể kết nối SQL Server.");
        }
    }
}
