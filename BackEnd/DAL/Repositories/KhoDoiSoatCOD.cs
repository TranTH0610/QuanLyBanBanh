using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Lưu đối soát có khóa/kiểm tra quyền tại lúc ghi; không thay đổi tiền thu hoặc đơn.</summary>
public sealed class KhoDoiSoatCOD : IKhoDoiSoatCOD
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối và transaction theo request.</summary>
    public KhoDoiSoatCOD(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Không mặc định Admin có quyền ghi bàn giao của nhân viên; kiểm tra đúng vai trò/loại hồ sơ.</summary>
    public int TimNhanVienTheoTaiKhoan(int maTaiKhoan, string vaiTro)
    {
        if (vaiTro is not ("NHAN_VIEN" or "ADMIN"))
        {
            return 0;
        }
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT n.nhan_vien_id FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
            WHERE a.tai_khoan_id=@tai_khoan AND a.vai_tro=@vai_tro AND a.trang_thai=N'ACTIVE'
                AND n.trang_thai=N'ACTIVE' AND n.loai_nhan_vien=@loai;
            """, ketNoi);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        lenh.Parameters.Add("@vai_tro", SqlDbType.NVarChar, 20).Value = vaiTro;
        lenh.Parameters.Add("@loai", SqlDbType.NVarChar, 20).Value = vaiTro == "ADMIN" ? "ADMIN" : "CUA_HANG";
        return lenh.ExecuteScalar() is int maNhanVien ? maNhanVien : 0;
    }

    /// <summary>Đọc bản hiện tại, dùng kết nối transaction nếu đã khóa.</summary>
    public DoiSoatCOD? TimTheoPhieu(int maPhieuThu)
    {
        const string sql = """
            SELECT doi_soat_id,phieu_thu_id,so_tien_ban_giao,ket_qua_doi_soat,huong_xu_ly,thoi_diem_doi_soat,nguoi_doi_soat_id
            FROM dbo.DOI_SOAT_COD WHERE phieu_thu_id=@phieu;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@phieu", SqlDbType.Int).Value = maPhieuThu;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return new DoiSoatCOD(this)
        {
            MaDoiSoat = dong.GetInt32(0),
            MaPhieuThu = dong.GetInt32(1),
            SoTienBanGiao = dong.GetDecimal(2),
            KetQuaDoiSoat = dong.GetString(3),
            HuongXuLy = dong.IsDBNull(4) ? null : dong.GetString(4),
            ThoiDiemDoiSoat = DateTime.SpecifyKind(dong.GetDateTime(5), DateTimeKind.Utc),
            MaNguoiDoiSoat = dong.GetInt32(6)
        };
    }

    /// <summary>Chỉ dùng khoản COD thực thu hợp lệ của đơn hoàn thành.</summary>
    public decimal? LaySoTienDaThu(int maPhieuThu)
    {
        const string sql = """
            SELECT p.so_tien_thu FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
            JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id WHERE p.phieu_thu_id=@phieu
                AND d.trang_thai_don=N'HOAN_THANH' AND l.ket_qua_lan_giao=N'THANH_CONG' AND p.so_tien_thu=d.tong_cod;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@phieu", SqlDbType.Int).Value = maPhieuThu;
        return lenh.ExecuteScalar() is decimal soTien ? soTien : null;
    }

    /// <summary>INSERT duy nhất, kiểm tra lại người nhận/phiếu/kết quả tại lúc ghi.</summary>
    public int GhiNhanBanGiao(DoiSoatCOD doiSoat)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT dbo.DOI_SOAT_COD(phieu_thu_id,so_tien_ban_giao,ket_qua_doi_soat,huong_xu_ly,thoi_diem_doi_soat,nguoi_doi_soat_id)
            OUTPUT INSERTED.doi_soat_id
            SELECT p.phieu_thu_id,@tien,@kq,@huong,@luc,@nguoi FROM dbo.PHIEU_THU_COD p
            JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
            WHERE p.phieu_thu_id=@phieu AND d.trang_thai_don=N'HOAN_THANH' AND l.ket_qua_lan_giao=N'THANH_CONG'
                AND p.so_tien_thu=d.tong_cod AND @tien>=0
                AND @kq=CASE WHEN @tien=p.so_tien_thu THEN N'DU_TIEN' WHEN @tien<p.so_tien_thu THEN N'THIEU_TIEN' ELSE N'THUA_TIEN' END
                AND EXISTS (SELECT 1 FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
                    WHERE n.nhan_vien_id=@nguoi AND n.loai_nhan_vien=N'CUA_HANG' AND n.trang_thai=N'ACTIVE'
                    AND a.vai_tro=N'NHAN_VIEN' AND a.trang_thai=N'ACTIVE')
                AND NOT EXISTS (SELECT 1 FROM dbo.DOI_SOAT_COD WITH (UPDLOCK,HOLDLOCK) WHERE phieu_thu_id=p.phieu_thu_id);
            """);
        lenh.Parameters.Add("@phieu", SqlDbType.Int).Value = doiSoat.MaPhieuThu;
        KhoChiTietDon.ThemTien(lenh, "@tien", doiSoat.SoTienBanGiao);
        lenh.Parameters.Add("@kq", SqlDbType.NVarChar, 20).Value = doiSoat.KetQuaDoiSoat;
        lenh.Parameters.Add("@huong", SqlDbType.NVarChar, 255).Value = (object?)doiSoat.HuongXuLy ?? DBNull.Value;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = doiSoat.ThoiDiemDoiSoat;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = doiSoat.MaNguoiDoiSoat;
        return lenh.ExecuteScalar() is int maDoiSoat ? maDoiSoat : 0;
    }

    /// <summary>Không sửa tiền; so thời điểm phiên bản để không ghi đè dữ liệu vừa được người khác cập nhật.</summary>
    public bool CapNhatKetQua(int maDoiSoat, string ketQua, string? huongXuLy, int maNguoiDoiSoat,
        DateTime thoiDiemDaDoc, DateTime thoiDiemMoi)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE s SET ket_qua_doi_soat=@kq,huong_xu_ly=@huong,nguoi_doi_soat_id=@nguoi,thoi_diem_doi_soat=@moi
            FROM dbo.DOI_SOAT_COD s JOIN dbo.PHIEU_THU_COD p ON p.phieu_thu_id=s.phieu_thu_id
            JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
            WHERE s.doi_soat_id=@doi AND s.thoi_diem_doi_soat=@cu AND d.trang_thai_don=N'HOAN_THANH'
                AND l.ket_qua_lan_giao=N'THANH_CONG' AND p.so_tien_thu=d.tong_cod
                AND (@kq=N'DANG_XU_LY' OR @kq=CASE WHEN s.so_tien_ban_giao=p.so_tien_thu THEN N'DU_TIEN'
                    WHEN s.so_tien_ban_giao<p.so_tien_thu THEN N'THIEU_TIEN' ELSE N'THUA_TIEN' END)
                AND EXISTS (SELECT 1 FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
                    WHERE n.nhan_vien_id=@nguoi AND n.loai_nhan_vien=N'ADMIN' AND n.trang_thai=N'ACTIVE'
                    AND a.vai_tro=N'ADMIN' AND a.trang_thai=N'ACTIVE');
            """);
        lenh.Parameters.Add("@doi", SqlDbType.Int).Value = maDoiSoat;
        lenh.Parameters.Add("@kq", SqlDbType.NVarChar, 20).Value = ketQua;
        lenh.Parameters.Add("@huong", SqlDbType.NVarChar, 255).Value = (object?)huongXuLy ?? DBNull.Value;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNguoiDoiSoat;
        lenh.Parameters.Add("@cu", SqlDbType.DateTime2).Value = thoiDiemDaDoc;
        lenh.Parameters.Add("@moi", SqlDbType.DateTime2).Value = thoiDiemMoi;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>Khóa theo thứ tự đơn → phiếu → ghi nhận/khoảng khóa duy nhất của phiếu.</summary>
    public void KhoaTheoPhieu(int maPhieuThu)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            DECLARE @don INT;
            SELECT @don=l.don_hang_id FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
                WHERE p.phieu_thu_id=@phieu;
            IF @don IS NULL SELECT 0;
            ELSE BEGIN
                SELECT don_hang_id FROM dbo.DON_HANG WITH (UPDLOCK,HOLDLOCK) WHERE don_hang_id=@don;
                SELECT phieu_thu_id FROM dbo.PHIEU_THU_COD WITH (UPDLOCK,HOLDLOCK) WHERE phieu_thu_id=@phieu;
                SELECT doi_soat_id FROM dbo.DOI_SOAT_COD WITH (UPDLOCK,HOLDLOCK) WHERE phieu_thu_id=@phieu;
            END;
            """);
        lenh.Parameters.Add("@phieu", SqlDbType.Int).Value = maPhieuThu;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read() || dong.GetInt32(0) == 0)
        {
            throw new KeyNotFoundException("Không tìm thấy phiếu thu COD.");
        }
        while (dong.NextResult())
        {
            while (dong.Read())
            {
                // Tiêu thụ hết các result set để thực hiện đủ lệnh khóa trước khi xử lý nghiệp vụ.
            }
        }
    }

    /// <summary>Ghép thông tin hiển thị theo phiếu thật, không lấy tên người giao từ dữ liệu mẫu.</summary>
    public (string MaDon, string NguoiGiao)? LayThongTinPhieu(int maPhieuThu)
    {
        const string sql = """
            SELECT d.ma_don,n.ho_ten FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
            JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id JOIN dbo.NHAN_VIEN n ON n.nhan_vien_id=p.nguoi_giao_xac_nhan
            WHERE p.phieu_thu_id=@phieu;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@phieu", SqlDbType.Int).Value = maPhieuThu;
        using SqlDataReader dong = lenh.ExecuteReader();
        return dong.Read() ? (dong.GetString(0), dong.GetString(1)) : null;
    }

    /// <summary>Đọc tên hồ sơ tương ứng với định danh nhân viên.</summary>
    public string LayTenNhanVien(int maNhanVien)
    {
        const string sql = "SELECT ho_ten FROM dbo.NHAN_VIEN WHERE nhan_vien_id=@nguoi;";
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNhanVien;
        return lenh.ExecuteScalar() as string ?? "Không có thông tin";
    }
}
