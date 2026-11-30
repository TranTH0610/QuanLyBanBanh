using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc và sửa DIA_CHI_GIAO theo đúng chủ sở hữu, không chạm dữ liệu DON_HANG.</summary>
public sealed class KhoDiaChiGiao : IKhoDiaChiGiao
{
    private readonly SqlConnectionFactory _boTaoKetNoi;
    private readonly GiaoDichDuLieu _giaoDich;

    /// <summary>Nhận kết nối đọc và giao dịch ghi trong cùng phạm vi yêu cầu.</summary>
    public KhoDiaChiGiao(SqlConnectionFactory boTaoKetNoi, GiaoDichDuLieu giaoDich)
    {
        _boTaoKetNoi = boTaoKetNoi;
        _giaoDich = giaoDich;
    }

    /// <summary>Trả danh sách địa chỉ thật, mặc định trước rồi đến mã địa chỉ.</summary>
    public List<DiaChiGiao> LayTheoKhach(int maKhachHang)
    {
        const string cauLenh = """
            SELECT dia_chi_id, khach_hang_id, nguoi_nhan, so_dien_thoai_nhan, dia_chi_day_du, la_mac_dinh
            FROM dbo.DIA_CHI_GIAO WHERE khach_hang_id = @khach
            ORDER BY la_mac_dinh DESC, dia_chi_id;
            """;
        using SqlConnection ketNoi = _boTaoKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(cauLenh, ketNoi);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<DiaChiGiao> ketQua = [];
        while (dong.Read())
        {
            ketQua.Add(new DiaChiGiao(this)
            {
                MaDiaChi = dong.GetInt32(0),
                MaKhachHang = dong.GetInt32(1),
                NguoiNhan = dong.GetString(2),
                SoDienThoaiNhan = dong.GetString(3),
                DiaChiDayDu = dong.GetString(4),
                LaMacDinh = dong.GetBoolean(5)
            });
        }

        return ketQua;
    }

    /// <summary>Tạo địa chỉ với cờ mặc định ban đầu tắt; BLL quyết định gọi DatLamMacDinh trong cùng giao dịch.</summary>
    public DiaChiGiao TaoDiaChi(int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu)
    {
        KhoaHoSoDangHoatDong(maKhachHang);
        const string cauLenh = """
            INSERT INTO dbo.DIA_CHI_GIAO (khach_hang_id, nguoi_nhan, so_dien_thoai_nhan, dia_chi_day_du, la_mac_dinh)
            OUTPUT INSERTED.dia_chi_id VALUES (@khach, @nguoi_nhan, @dien_thoai, @dia_chi, 0);
            """;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        lenh.Parameters.Add("@nguoi_nhan", SqlDbType.NVarChar, 100).Value = nguoiNhan;
        lenh.Parameters.Add("@dien_thoai", SqlDbType.NVarChar, 15).Value = soDienThoaiNhan;
        lenh.Parameters.Add("@dia_chi", SqlDbType.NVarChar, 300).Value = diaChiDayDu;

        return new DiaChiGiao(this)
        {
            MaDiaChi = (int)lenh.ExecuteScalar()!,
            MaKhachHang = maKhachHang,
            NguoiNhan = nguoiNhan,
            SoDienThoaiNhan = soDienThoaiNhan,
            DiaChiDayDu = diaChiDayDu,
            LaMacDinh = false
        };
    }

    /// <summary>Chỉ sửa địa chỉ thuộc hồ sơ đang hoạt động; kiểm tra lại quyền tại lúc ghi.</summary>
    public void CapNhatDiaChi(
        int maDiaChi, int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu)
    {
        KhoaHoSoDangHoatDong(maKhachHang);
        const string cauLenh = """
            UPDATE dbo.DIA_CHI_GIAO
            SET nguoi_nhan = @nguoi_nhan, so_dien_thoai_nhan = @dien_thoai, dia_chi_day_du = @dia_chi
            WHERE dia_chi_id = @ma AND khach_hang_id = @khach;
            """;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maDiaChi;
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        lenh.Parameters.Add("@nguoi_nhan", SqlDbType.NVarChar, 100).Value = nguoiNhan;
        lenh.Parameters.Add("@dien_thoai", SqlDbType.NVarChar, 15).Value = soDienThoaiNhan;
        lenh.Parameters.Add("@dia_chi", SqlDbType.NVarChar, 300).Value = diaChiDayDu;
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Địa chỉ không còn tồn tại. Vui lòng tải lại trang.");
        }
    }

    /// <summary>Khóa cùng hồ sơ trước khi đổi cờ để hai yêu cầu không tạo hai địa chỉ mặc định.</summary>
    public void DatLamMacDinh(int maDiaChi, int maKhachHang)
    {
        KhoaHoSoDangHoatDong(maKhachHang);
        const string cauLenh = """
            UPDATE dbo.DIA_CHI_GIAO
            SET la_mac_dinh = CASE WHEN dia_chi_id = @ma THEN 1 ELSE 0 END
            WHERE khach_hang_id = @khach AND EXISTS (
                SELECT 1 FROM dbo.DIA_CHI_GIAO WHERE dia_chi_id = @ma AND khach_hang_id = @khach);
            """;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@ma", SqlDbType.Int).Value = maDiaChi;
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        if (lenh.ExecuteNonQuery() < 1)
        {
            throw new InvalidOperationException("Địa chỉ không còn tồn tại. Vui lòng tải lại trang.");
        }
    }

    /// <summary>Giữ khóa hồ sơ đến hết giao dịch và từ chối tài khoản hoặc hồ sơ đã bị khóa.</summary>
    private void KhoaHoSoDangHoatDong(int maKhachHang)
    {
        const string cauLenh = """
            SELECT k.khach_hang_id FROM dbo.KHACH_HANG k WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.TAI_KHOAN t ON t.tai_khoan_id = k.tai_khoan_id
            WHERE k.khach_hang_id = @khach AND k.trang_thai = N'NORMAL'
                AND t.trang_thai = N'ACTIVE' AND t.vai_tro = N'KHACH_HANG';
            """;
        using SqlCommand lenh = _giaoDich.TaoLenhGhi(cauLenh);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        if (lenh.ExecuteScalar() is null)
        {
            throw new InvalidOperationException("Hồ sơ không còn hoạt động. Vui lòng đăng nhập lại.");
        }
    }
}
