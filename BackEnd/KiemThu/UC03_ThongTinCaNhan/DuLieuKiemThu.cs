using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using LoViSong.API.Configuration;
using LoViSong.Contracts.Responses.DungChung.UC01_DangNhap;
using LoViSong.Contracts.Responses.KhachHang.UC02_DangKy;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;

namespace LoViSong.KiemThu.UC03_ThongTinCaNhan;

/// <summary>Quản lý tài khoản và dữ liệu tạm của UC-03, không sử dụng tài khoản người dùng thật.</summary>
internal sealed class DuLieuKiemThu
{
    private readonly string _chuoiKetNoi;
    private readonly CauHinhDangNhap _cauHinhPhien;

    public string TienTo { get; } = "cn_" + Guid.NewGuid().ToString("N")[..18];
    public string MatKhau { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18));
    public string DienThoaiA { get; } = "09" + RandomNumberGenerator.GetInt32(10000000, 50000000);
    public string DienThoaiB { get; } = "09" + RandomNumberGenerator.GetInt32(50000000, 90000000);
    public int MaKhachA { get; private set; }
    public int MaKhachB { get; private set; }
    public int MaTaiKhoanA { get; private set; }
    public string MaTruyCapA { get; private set; } = string.Empty;
    public string MaTruyCapB { get; private set; } = string.Empty;
    public string TenA => TienTo + "a";
    public string TenB => TienTo + "b";
    public string EmailB => TienTo + "b@example.test";

    /// <summary>Nhận cấu hình SQL và khóa phiên cục bộ, không in các giá trị này ra log.</summary>
    public DuLieuKiemThu(string chuoiKetNoi, CauHinhDangNhap cauHinhPhien)
    {
        _chuoiKetNoi = chuoiKetNoi;
        _cauHinhPhien = cauHinhPhien;
    }

    /// <summary>Tạo hai khách qua API thật rồi thêm đơn cũ để kiểm tra snapshot không đổi.</summary>
    public async Task TaoAsync(HttpClient mayKhach)
    {
        PhanHoiDangKy khachA = await DangKyAsync(mayKhach, TenA, DienThoaiA, null, "Khách kiểm tra A");
        PhanHoiDangKy khachB = await DangKyAsync(mayKhach, TenB, DienThoaiB, EmailB, "Khách kiểm tra B");
        MaKhachA = khachA.MaKhachHang;
        MaKhachB = khachB.MaKhachHang;
        MaTaiKhoanA = khachA.MaTaiKhoan;
        MaTruyCapA = await DangNhapAsync(mayKhach, TenA);
        MaTruyCapB = await DangNhapAsync(mayKhach, TenB);

        const string cauLenh = """
            INSERT INTO dbo.DON_HANG (ma_don, khach_hang_id, trang_thai_don, nguoi_nhan,
                so_dien_thoai_nhan, dia_chi_giao_snapshot, ghi_chu, phi_giao_hang, tong_cod, created_at)
            VALUES (@ma_don, @khach, N'CHO_XAC_NHAN', N'Người nhận snapshot', N'0900000000',
                N'Địa chỉ snapshot ban đầu', NULL, 0, 0, SYSUTCDATETIME());
            """;
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@ma_don", SqlDbType.NVarChar, 30).Value = TienTo + "don";
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = MaKhachA;
        await lenh.ExecuteNonQueryAsync();
    }

    /// <summary>Đăng ký tài khoản thử bằng đúng luồng người dùng; lỗi không ghi lại mật khẩu hoặc body.</summary>
    private async Task<PhanHoiDangKy> DangKyAsync(
        HttpClient mayKhach, string tenDangNhap, string dienThoai, string? email, string hoTen)
    {
        using HttpResponseMessage phanHoi = await mayKhach.PostAsJsonAsync("/api/dang-ky", new
        {
            TenDangNhap = tenDangNhap,
            MatKhau,
            XacNhanMatKhau = MatKhau,
            HoTen = hoTen,
            SoDienThoai = dienThoai,
            Email = email
        });
        phanHoi.EnsureSuccessStatusCode();
        return (await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangKy>())!;
    }

    /// <summary>Lấy phiên thật từ UC-01 để kiểm tra UC-03 có bảo vệ.</summary>
    private async Task<string> DangNhapAsync(HttpClient mayKhach, string tenDangNhap)
    {
        using HttpResponseMessage phanHoi = await mayKhach.PostAsJsonAsync("/api/dang-nhap", new
        {
            TenDangNhap = tenDangNhap, MatKhau
        });
        phanHoi.EnsureSuccessStatusCode();
        return (await phanHoi.Content.ReadFromJsonAsync<PhanHoiDangNhap>())!.MaTruyCap;
    }

    /// <summary>Tạo phiên kiểm tra vai trò hoặc hết hạn, không tạo thêm tài khoản nội bộ thường trực.</summary>
    public string TaoPhien(string vaiTro, bool hetHan = false, bool saiChuKy = false)
    {
        DateTime batDau = DateTime.UtcNow.AddMinutes(hetHan ? -3 : -1);
        DateTime ketThuc = DateTime.UtcNow.AddMinutes(hetHan ? -1 : 5);
        SymmetricSecurityKey khoa = saiChuKy
            ? new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(48))
            : _cauHinhPhien.TaoKhoaBaoMat();
        JwtSecurityToken phien = new(
            issuer: _cauHinhPhien.NoiPhatHanh,
            audience: _cauHinhPhien.NoiSuDung,
            claims: [new Claim("sub", MaTaiKhoanA.ToString()), new Claim("role", vaiTro)],
            notBefore: batDau,
            expires: ketThuc,
            signingCredentials: new SigningCredentials(khoa, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(phien);
    }

    /// <summary>Đổi trạng thái đúng hồ sơ thử để kiểm tra việc từ chối quyền truy cập.</summary>
    public void DoiTrangThaiHoSo(string trangThai)
    {
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new("UPDATE dbo.KHACH_HANG SET trang_thai = @trang_thai WHERE khach_hang_id = @ma;", ketNoi);
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = MaKhachA;
        lenh.ExecuteNonQuery();
    }

    /// <summary>Đối chiếu snapshot của đơn thử sau khi thay liên hệ và địa chỉ.</summary>
    public bool SnapshotKhongDoi()
    {
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new("""
            SELECT COUNT(*) FROM dbo.DON_HANG WHERE ma_don = @ma
                AND nguoi_nhan = N'Người nhận snapshot' AND so_dien_thoai_nhan = N'0900000000'
                AND dia_chi_giao_snapshot = N'Địa chỉ snapshot ban đầu';
            """, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.NVarChar, 30).Value = TienTo + "don";
        return (int)lenh.ExecuteScalar()! == 1;
    }

    /// <summary>Chỉ xóa dữ liệu có tiền tố riêng của lần chạy, theo thứ tự khóa ngoại.</summary>
    public void DonDuLieu()
    {
        const string cauLenh = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DELETE d FROM dbo.DON_HANG d JOIN dbo.KHACH_HANG k ON k.khach_hang_id = d.khach_hang_id
                JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
                WHERE LEFT(t.ten_dang_nhap, LEN(@tien_to)) = @tien_to;
            DELETE d FROM dbo.DIA_CHI_GIAO d JOIN dbo.KHACH_HANG k ON k.khach_hang_id = d.khach_hang_id
                JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
                WHERE LEFT(t.ten_dang_nhap, LEN(@tien_to)) = @tien_to;
            DELETE k FROM dbo.KHACH_HANG k JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
                WHERE LEFT(t.ten_dang_nhap, LEN(@tien_to)) = @tien_to;
            DELETE FROM dbo.TAI_KHOAN WHERE LEFT(ten_dang_nhap, LEN(@tien_to)) = @tien_to;
            COMMIT;
            """;
        using SqlConnection ketNoi = MoKetNoi();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@tien_to", SqlDbType.NVarChar, 50).Value = TienTo;
        lenh.ExecuteNonQuery();
        Console.WriteLine("Đã dọn dữ liệu kiểm tra UC-03.");
    }

    /// <summary>Mở kết nối riêng cho dữ liệu kiểm tra và giao quyền giải phóng cho bên gọi.</summary>
    private SqlConnection MoKetNoi()
    {
        SqlConnection ketNoi = new(_chuoiKetNoi);
        ketNoi.Open();
        return ketNoi;
    }

    /// <summary>Tạo yêu cầu có hoặc không có phiên, không thay đổi header chung giữa hai khách.</summary>
    public static HttpRequestMessage TaoYeuCau(HttpMethod phuongThuc, string duongDan, string? maTruyCap, object? duLieu = null)
    {
        HttpRequestMessage yeuCau = new(phuongThuc, duongDan);
        if (maTruyCap is not null)
        {
            yeuCau.Headers.Authorization = new AuthenticationHeaderValue("Bearer", maTruyCap);
        }

        if (duLieu is not null)
        {
            yeuCau.Content = JsonContent.Create(duLieu);
        }

        return yeuCau;
    }
}
