using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Lưu đơn/hoàn tất đặt và khóa sản phẩm; không thay schema hoặc giảm tồn vật lý.</summary>
public sealed class KhoDonHang : IKhoDonHang
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận bộ tạo kết nối và transaction chung.</summary>
    public KhoDonHang(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Giữ khóa đơn trước đọc/ghi, cùng thứ tự với hủy và kết quả giao.</summary>
    public void KhoaXuLyDon(int maDonHang)
    {
        using var lenh = giaoDich.TaoLenhGhi("SELECT don_hang_id FROM dbo.DON_HANG WITH (UPDLOCK,HOLDLOCK) WHERE don_hang_id=@don;");
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        if (lenh.ExecuteScalar() is null)
        {
            throw new KeyNotFoundException("Không tìm thấy đơn hàng.");
        }
    }

    /// <summary>Kiểm tra cả phiếu trên những lần giao cũ, không chỉ lần cuối.</summary>
    public bool DaCoThuCOD(int maDonHang)
    {
        const string sql = "SELECT COUNT(*) FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id WHERE l.don_hang_id=@don;";
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using var lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        return (int)lenh.ExecuteScalar()! > 0;
    }

    /// <summary>UC-13: chuyển có điều kiện; chỉ bàn giao sau khi tạo lần giao mới nhất.</summary>
    public bool ChuyenTrangThai(int maDonHang, string trangThaiTu, string trangThaiDen)
    {
        using var lenh = giaoDich.TaoLenhGhi("""
            UPDATE d SET trang_thai_don=@den FROM dbo.DON_HANG d
            WHERE d.don_hang_id=@don AND d.trang_thai_don=@tu
                AND ((@tu=N'CHO_XAC_NHAN' AND @den IN (N'DA_XAC_NHAN',N'TU_CHOI'))
                    OR (@tu=N'DA_XAC_NHAN' AND @den=N'DANG_LAM')
                    OR (@tu IN (N'DANG_LAM',N'GIAO_THAT_BAI') AND @den=N'DANG_GIAO')
                    OR (@tu=N'GIAO_THAT_BAI' AND @den=N'DA_HUY'))
                AND NOT EXISTS (SELECT 1 FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
                    WHERE l.don_hang_id=d.don_hang_id)
                AND (@den<>N'DANG_GIAO' OR EXISTS (SELECT 1 FROM dbo.LAN_GIAO l WHERE l.don_hang_id=d.don_hang_id
                    AND l.ket_qua_lan_giao=N'DANG_GIAO' AND NOT EXISTS (SELECT 1 FROM dbo.LAN_GIAO moi
                        WHERE moi.don_hang_id=d.don_hang_id AND moi.lan_thu>l.lan_thu)));
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        lenh.Parameters.Add("@tu", SqlDbType.NVarChar, 20).Value = trangThaiTu;
        lenh.Parameters.Add("@den", SqlDbType.NVarChar, 20).Value = trangThaiDen;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>UC-12: lọc theo ngày tạo đơn và trạng thái bằng tham số SQL.</summary>
    public List<DonHang> LocTheoThoiGian(DateTime tuNgay, DateTime denNgay, string trangThai)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT don_hang_id,ma_don,khach_hang_id,trang_thai_don,nguoi_nhan,so_dien_thoai_nhan,
                dia_chi_giao_snapshot,ghi_chu,phi_giao_hang,tong_cod,created_at
            FROM dbo.DON_HANG WHERE created_at>=@tu AND created_at<=@den
                AND (@trang_thai=N'' OR trang_thai_don=@trang_thai)
            ORDER BY created_at,don_hang_id;
            """, ketNoi);
        lenh.Parameters.Add("@tu", SqlDbType.DateTime2).Value = tuNgay;
        lenh.Parameters.Add("@den", SqlDbType.DateTime2).Value = denNgay;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = trangThai;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<DonHang> ketQua = new();
        while (dong.Read())
        {
            ketQua.Add(DocDon(dong));
        }

        return ketQua;
    }

    /// <summary>Đọc đúng kết nối transaction nếu đơn đã được khóa bởi thao tác giao hàng.</summary>
    public DonHang? TimTheoMaId(int maDonHang)
    {
        const string sql = """
            SELECT don_hang_id,ma_don,khach_hang_id,trang_thai_don,nguoi_nhan,so_dien_thoai_nhan,
                dia_chi_giao_snapshot,ghi_chu,phi_giao_hang,tong_cod,created_at
            FROM dbo.DON_HANG WHERE don_hang_id=@don;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        return dong.Read() ? DocDon(dong) : null;
    }

    /// <summary>Chỉ hoàn thành khi có phiếu thu đủ; thất bại phải chưa có thu và có kết quả lần giao mới nhất.</summary>
    public bool GhiKetQuaGiao(int maDonHang, string trangThaiDen)
    {
        if (trangThaiDen is not ("HOAN_THANH" or "GIAO_THAT_BAI"))
        {
            throw new ArgumentException("Trạng thái kết quả giao không hợp lệ.");
        }

        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE d SET trang_thai_don=@den FROM dbo.DON_HANG d
            WHERE d.don_hang_id=@don AND d.trang_thai_don=N'DANG_GIAO'
              AND EXISTS (SELECT 1 FROM dbo.LAN_GIAO l WHERE l.don_hang_id=d.don_hang_id
                AND NOT EXISTS (SELECT 1 FROM dbo.LAN_GIAO moi WHERE moi.don_hang_id=l.don_hang_id AND moi.lan_thu>l.lan_thu)
                AND ((@den=N'HOAN_THANH' AND l.ket_qua_lan_giao=N'THANH_CONG'
                    AND EXISTS (SELECT 1 FROM dbo.PHIEU_THU_COD p WHERE p.lan_giao_id=l.lan_giao_id AND p.so_tien_thu=d.tong_cod))
                  OR (@den=N'GIAO_THAT_BAI' AND l.ket_qua_lan_giao=N'THAT_BAI'
                    AND NOT EXISTS (SELECT 1 FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO x ON x.lan_giao_id=p.lan_giao_id
                        WHERE x.don_hang_id=d.don_hang_id))));
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        lenh.Parameters.Add("@den", SqlDbType.NVarChar, 20).Value = trangThaiDen;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>Đọc đơn theo chủ sở hữu, sắp mới nhất trước; không cần đọc chi tiết cho từng đơn.</summary>
    public List<DonHang> LayTheoKhach(int maKhachHang)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT don_hang_id, ma_don, khach_hang_id, trang_thai_don, nguoi_nhan, so_dien_thoai_nhan,
                dia_chi_giao_snapshot, ghi_chu, phi_giao_hang, tong_cod, created_at
            FROM dbo.DON_HANG WHERE khach_hang_id = @khach ORDER BY created_at DESC, don_hang_id DESC;
            """, ketNoi);
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<DonHang> cacDon = new();
        while (dong.Read())
        {
            cacDon.Add(DocDon(dong));
        }

        return cacDon;
    }

    /// <summary>Cập nhật có điều kiện trong transaction; chống hủy lặp và cạnh tranh với nhân viên.</summary>
    public bool HuyDon(int maDonHang, int maKhachHang)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE dbo.DON_HANG SET trang_thai_don = N'DA_HUY'
            WHERE don_hang_id = @don AND khach_hang_id = @khach AND trang_thai_don = N'CHO_XAC_NHAN';
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>Ghi đơn mới; tổng ban đầu bằng phí giao, được cập nhật sau khi tạo đủ chi tiết.</summary>
    public int TaoDon(DonHang donHang)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT INTO dbo.DON_HANG (ma_don, khach_hang_id, trang_thai_don, nguoi_nhan, so_dien_thoai_nhan,
                dia_chi_giao_snapshot, ghi_chu, phi_giao_hang, tong_cod, created_at)
            OUTPUT INSERTED.don_hang_id VALUES (@ma, @khach, @trang_thai, @nguoi, @sdt, @dia_chi, @ghi_chu, @phi, @tong, @luc);
            """);
        lenh.Parameters.Add("@ma", SqlDbType.NVarChar, 30).Value = donHang.MaDon;
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = donHang.MaKhachHang;
        lenh.Parameters.Add("@trang_thai", SqlDbType.NVarChar, 20).Value = donHang.TrangThaiDon;
        lenh.Parameters.Add("@nguoi", SqlDbType.NVarChar, 100).Value = donHang.NguoiNhan;
        lenh.Parameters.Add("@sdt", SqlDbType.NVarChar, 15).Value = donHang.SoDienThoaiNhan;
        lenh.Parameters.Add("@dia_chi", SqlDbType.NVarChar, 300).Value = donHang.DiaChiGiaoLucDat;
        lenh.Parameters.Add("@ghi_chu", SqlDbType.NVarChar, 255).Value = (object?)donHang.GhiChu ?? DBNull.Value;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = donHang.ThoiDiemTao;
        KhoChiTietDon.ThemTien(lenh, "@phi", donHang.PhiGiaoHang);
        KhoChiTietDon.ThemTien(lenh, "@tong", donHang.TongCOD);
        return (int)lenh.ExecuteScalar()!;
    }

    /// <summary>Lưu tổng cuối sau khi Domain tính, không tự tính giá từ dữ liệu trình duyệt.</summary>
    public void LuuTongCOD(int maDonHang, decimal tongCOD)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("UPDATE dbo.DON_HANG SET tong_cod = @tong WHERE don_hang_id = @don;");
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        KhoChiTietDon.ThemTien(lenh, "@tong", tongCOD);
        if (lenh.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Không cập nhật được tổng đơn.");
        }
    }

    /// <summary>Đọc xác nhận của chính khách, kể cả lúc kiểm tra một yêu cầu đã được xử lý.</summary>
    public DonHang? TimKetQua(string maDon, int maKhachHang, bool trongGiaoDich)
    {
        const string sql = """
            SELECT don_hang_id, ma_don, khach_hang_id, trang_thai_don, nguoi_nhan, so_dien_thoai_nhan,
                dia_chi_giao_snapshot, ghi_chu, phi_giao_hang, tong_cod, created_at
            FROM dbo.DON_HANG WHERE ma_don = @ma AND khach_hang_id = @khach;
            """;
        using SqlConnection? ketNoi = trongGiaoDich ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = trongGiaoDich ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@ma", SqlDbType.NVarChar, 30).Value = maDon;
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = maKhachHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return DocDon(dong);
    }

    /// <summary>Ánh xạ cùng một tập cột cho danh sách và chi tiết, giữ nguyên snapshot.</summary>
    private DonHang DocDon(SqlDataReader dong)
    {
        return new DonHang(this)
        {
            MaDonHang = dong.GetInt32(0),
            MaDon = dong.GetString(1),
            MaKhachHang = dong.GetInt32(2),
            TrangThaiDon = dong.GetString(3),
            NguoiNhan = dong.GetString(4),
            SoDienThoaiNhan = dong.GetString(5),
            DiaChiGiaoLucDat = dong.GetString(6),
            GhiChu = dong.IsDBNull(7) ? null : dong.GetString(7),
            PhiGiaoHang = dong.GetDecimal(8),
            TongCOD = dong.GetDecimal(9),
            ThoiDiemTao = dong.GetDateTime(10)
        };
    }

    /// <summary>Ghi lịch sử ban đầu và xóa đúng mục giỏ chủ đơn sau khi đã lưu tổng/chi tiết thành công.</summary>
    public void HoanTatDatDon(DonHang donHang, int maTaiKhoan, int maGioHang)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT INTO dbo.LICH_SU_DON (don_hang_id, trang_thai_tu, trang_thai_den, thoi_diem_chuyen, nguoi_thuc_hien_fk, ghi_chu)
            VALUES (@don, NULL, N'CHO_XAC_NHAN', SYSUTCDATETIME(), @tai_khoan, N'Khách đặt bánh trực tuyến, thanh toán COD.');
            DELETE m FROM dbo.MUC_GIO_HANG m JOIN dbo.GIO_HANG g ON g.gio_hang_id = m.gio_hang_id
                WHERE g.gio_hang_id = @gio AND g.khach_hang_id = @khach;
            UPDATE dbo.GIO_HANG SET updated_at = SYSUTCDATETIME() WHERE gio_hang_id = @gio AND khach_hang_id = @khach;
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = donHang.MaDonHang;
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        lenh.Parameters.Add("@gio", SqlDbType.Int).Value = maGioHang;
        lenh.Parameters.Add("@khach", SqlDbType.Int).Value = donHang.MaKhachHang;
        lenh.ExecuteNonQuery();
    }

    /// <summary>Khóa theo thứ tự mã do BLL cung cấp; mọi yêu cầu đọc hết sản phẩm trước khi giữ bất kỳ dòng nào.</summary>
    public void KhoaBanh(int maBanh)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            SELECT b.banh_id FROM dbo.BANH b WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.TON_BANH t WITH (UPDLOCK, HOLDLOCK) ON t.banh_id = b.banh_id
            JOIN dbo.DANH_MUC_BANH d WITH (HOLDLOCK) ON d.danh_muc_id = b.danh_muc_id
            WHERE b.banh_id = @banh;
            """);
        lenh.Parameters.Add("@banh", SqlDbType.Int).Value = maBanh;
        if (lenh.ExecuteScalar() is null)
        {
            throw new InvalidOperationException("Bánh không còn khả dụng. Vui lòng kiểm tra giỏ.");
        }
    }
}
