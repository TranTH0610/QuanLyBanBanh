using LoViSong.API.HealthChecks;
using LoViSong.DAL;

namespace LoViSong.API.Configuration;

/// <summary>
/// Đăng ký các thành phần kết nối và kiểm tra SQL Server.
/// </summary>
public static class DatabaseServiceRegistration
{
    /// <summary>
    /// Đọc chuỗi kết nối từ cấu hình và đăng ký dịch vụ dữ liệu dùng chung.
    /// </summary>
    public static IServiceCollection AddDatabaseServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("QuanLyBanBanh");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Chưa cấu hình ConnectionStrings:QuanLyBanBanh. " +
                "Hãy tạo appsettings.Local.json hoặc đặt biến môi trường tương ứng.");
        }

        services.AddSingleton(new SqlConnectionFactory(connectionString));

        services
            .AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("sql-server");

        return services;
    }
}
