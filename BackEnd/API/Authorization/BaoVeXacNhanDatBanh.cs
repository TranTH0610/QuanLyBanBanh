using System.Security.Cryptography;
using System.Text;
using LoViSong.API.Configuration;
using LoViSong.BLL.KhachHang.UC06_DatBanh;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.API.Authorization;

/// <summary>Ký dữ liệu xem trước bằng HMAC có mục đích riêng, không phát hành token đăng nhập hoặc ghi thêm DB.</summary>
public sealed class BaoVeXacNhanDatBanh : IBaoVeXacNhanDatBanh
{
    private readonly byte[] khoa;

    /// <summary>Dùng khóa cục bộ đã có, không ghi khóa hoặc nội dung xác nhận ra log.</summary>
    public BaoVeXacNhanDatBanh(CauHinhDangNhap cauHinh)
    {
        khoa = Encoding.UTF8.GetBytes(cauHinh.KhoaKy);
    }

    /// <summary>Ghép dữ liệu UTF-8 và chữ ký với mục đích riêng UC-06.</summary>
    public string Tao(string noiDung)
    {
        string duLieu = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(noiDung));
        return duLieu + "." + Base64UrlEncoder.Encode(Ky(duLieu));
    }

    /// <summary>So chữ ký bằng thời gian cố định trước khi giải mã nội dung.</summary>
    public string Doc(string maXacNhan)
    {
        try
        {
            string[] cacPhan = maXacNhan.Split('.');
            if (cacPhan.Length != 2 || maXacNhan.Length > 1000
                || !CryptographicOperations.FixedTimeEquals(Ky(cacPhan[0]), Base64UrlEncoder.DecodeBytes(cacPhan[1])))
            {
                throw new InvalidOperationException("Mã xác nhận không hợp lệ. Vui lòng tải lại trang đặt bánh.");
            }

            return Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(cacPhan[0]));
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Mã xác nhận không hợp lệ. Vui lòng tải lại trang đặt bánh.");
        }
    }

    /// <summary>Tách chữ ký xác nhận đặt bánh khỏi mọi mục đích ký khác của hệ thống.</summary>
    private byte[] Ky(string duLieu)
    {
        return HMACSHA256.HashData(khoa, Encoding.UTF8.GetBytes("LoViSong.DatBanh.v1:" + duLieu));
    }
}
