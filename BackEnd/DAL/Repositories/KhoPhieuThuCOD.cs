using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc/ghi phiếu thu với cùng transaction của lần giao, đơn và tồn.</summary>
public sealed class KhoPhieuThuCOD : IKhoPhieuThuCOD
{
    // Dùng cùng điều kiện thu đủ cho danh sách COD và chi tiết thực bán.
    // Chọn phiếu hợp lệ đầu tiên của mỗi đơn trước khi lọc kỳ để không đếm lại ở kỳ khác.
    internal const string TruyVanPhieuHopLe = """
        WITH PhieuHopLe AS (
            SELECT p.phieu_thu_id,p.lan_giao_id,p.so_tien_thu,p.thoi_diem_thu,p.nguoi_giao_xac_nhan,d.don_hang_id,
                ROW_NUMBER() OVER (PARTITION BY d.don_hang_id ORDER BY p.thoi_diem_thu,p.phieu_thu_id) AS thu_tu
            FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
            JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
            WHERE d.trang_thai_don=N'HOAN_THANH' AND l.ket_qua_lan_giao=N'THANH_CONG'
                AND p.so_tien_thu=d.tong_cod AND p.nguoi_giao_xac_nhan=l.giao_hang_id
        )
        """;

    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối và giao dịch dùng chung.</summary>
    public KhoPhieuThuCOD(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>Chỉ tra phiếu của đơn hoàn thành đã giao thành công, tiền thu khớp COD.</summary>
    public List<PhieuThuCOD> LayTheoKhoangNgay(DateTime tuNgay, DateTime denNgay)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new(TruyVanPhieuHopLe + """
            SELECT phieu_thu_id,lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan
            FROM PhieuHopLe WHERE thu_tu=1 AND thoi_diem_thu>=@tu AND thoi_diem_thu<=@den
            ORDER BY thoi_diem_thu DESC,phieu_thu_id DESC;
            """, ketNoi);
        lenh.Parameters.Add("@tu", SqlDbType.DateTime2).Value = tuNgay;
        lenh.Parameters.Add("@den", SqlDbType.DateTime2).Value = denNgay;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<PhieuThuCOD> cacPhieu = new();
        while (dong.Read())
        {
            cacPhieu.Add(DocPhieu(dong));
        }

        return cacPhieu;
    }

    /// <summary>Đọc cùng transaction khi phiếu đã khóa, chỉ trả khoản thu hợp lệ để đối soát.</summary>
    public PhieuThuCOD? TimTheoMa(int maPhieuThu)
    {
        const string sql = """
            SELECT p.phieu_thu_id,p.lan_giao_id,p.so_tien_thu,p.thoi_diem_thu,p.nguoi_giao_xac_nhan
            FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
            JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
            WHERE p.phieu_thu_id=@phieu AND d.trang_thai_don=N'HOAN_THANH'
                AND l.ket_qua_lan_giao=N'THANH_CONG' AND p.so_tien_thu=d.tong_cod;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@phieu", SqlDbType.Int).Value = maPhieuThu;
        using SqlDataReader dong = lenh.ExecuteReader();
        return dong.Read() ? DocPhieu(dong) : null;
    }

    /// <summary>Kiểm tra phiếu thu trước ghi; đọc cùng kết nối nếu đang xử lý giao hàng.</summary>
    public PhieuThuCOD? TimTheoLanGiao(int maLanGiao)
    {
        const string sql = """
            SELECT phieu_thu_id,lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan
            FROM dbo.PHIEU_THU_COD WHERE lan_giao_id=@lan;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@lan", SqlDbType.Int).Value = maLanGiao;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read())
        {
            return null;
        }

        return DocPhieu(dong);
    }

    /// <summary>Ánh xạ một tập cột dùng chung cho các phép tra cứu phiếu.</summary>
    private PhieuThuCOD DocPhieu(SqlDataReader dong)
    {
        return new PhieuThuCOD(this)
        {
            MaPhieuThu = dong.GetInt32(0),
            MaLanGiao = dong.GetInt32(1),
            SoTienThu = dong.GetDecimal(2),
            ThoiDiemThu = DateTime.SpecifyKind(dong.GetDateTime(3), DateTimeKind.Utc),
            MaNguoiGiaoXacNhan = dong.GetInt32(4)
        };
    }

    /// <summary>Đọc tổng COD sau khi đã ghi giao thành công, không cho thu lại trên lần giao khác của cùng đơn.</summary>
    public decimal? LayTongCODCanThu(int maLanGiao, int maNguoiGiao)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            SELECT d.tong_cod FROM dbo.LAN_GIAO l JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
            WHERE l.lan_giao_id=@lan AND l.giao_hang_id=@nguoi AND l.ket_qua_lan_giao=N'THANH_CONG'
                AND d.trang_thai_don=N'DANG_GIAO'
                AND NOT EXISTS (SELECT 1 FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO x ON x.lan_giao_id=p.lan_giao_id
                    WHERE x.don_hang_id=d.don_hang_id);
            """);
        lenh.Parameters.Add("@lan", SqlDbType.Int).Value = maLanGiao;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNguoiGiao;
        return lenh.ExecuteScalar() is decimal tong ? tong : null;
    }

    /// <summary>INSERT có điều kiện bảo vệ lại tổng tiền, người giao, thời điểm và chống thu trùng trên đơn.</summary>
    public int TaoPhieuThu(PhieuThuCOD phieuThu)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            INSERT dbo.PHIEU_THU_COD(lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan)
            OUTPUT INSERTED.phieu_thu_id
            SELECT l.lan_giao_id,@tien,@luc,@nguoi FROM dbo.LAN_GIAO l
            JOIN dbo.DON_HANG d ON d.don_hang_id=l.don_hang_id
            WHERE l.lan_giao_id=@lan AND l.giao_hang_id=@nguoi AND l.ket_qua_lan_giao=N'THANH_CONG'
                AND l.thoi_diem_ket_qua<=@luc AND d.trang_thai_don=N'DANG_GIAO' AND d.tong_cod=@tien
                AND NOT EXISTS (SELECT 1 FROM dbo.PHIEU_THU_COD p WITH (UPDLOCK,HOLDLOCK)
                    JOIN dbo.LAN_GIAO x ON x.lan_giao_id=p.lan_giao_id WHERE x.don_hang_id=d.don_hang_id);
            """);
        lenh.Parameters.Add("@lan", SqlDbType.Int).Value = phieuThu.MaLanGiao;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = phieuThu.MaNguoiGiaoXacNhan;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = phieuThu.ThoiDiemThu;
        KhoChiTietDon.ThemTien(lenh, "@tien", phieuThu.SoTienThu);
        return lenh.ExecuteScalar() is int ma ? ma : 0;
    }
}
