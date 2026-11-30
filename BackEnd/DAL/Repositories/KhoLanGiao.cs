using System.Data;
using LoViSong.Domain;
using Microsoft.Data.SqlClient;

namespace LoViSong.DAL.Repositories;

/// <summary>Đọc phân công và ghi kết quả giao, dùng chung với UC-13 khi triển khai.</summary>
public sealed class KhoLanGiao : IKhoLanGiao
{
    private readonly SqlConnectionFactory boKetNoi;
    private readonly GiaoDichDuLieu giaoDich;

    /// <summary>Nhận kết nối đọc và giao dịch của request.</summary>
    public KhoLanGiao(SqlConnectionFactory ketNoi, GiaoDichDuLieu giaoDichDuLieu)
    {
        boKetNoi = ketNoi;
        giaoDich = giaoDichDuLieu;
    }

    /// <summary>UC-13: đọc các lần giao cùng kết nối đang xử lý đơn.</summary>
    public List<LanGiao> LayTheoDon(int maDonHang)
    {
        const string sql = """
            SELECT lan_giao_id,don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,ly_do_that_bai,thoi_diem_ban_giao,thoi_diem_ket_qua
            FROM dbo.LAN_GIAO WHERE don_hang_id=@don ORDER BY lan_thu;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using var lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = maDonHang;
        using var dong = lenh.ExecuteReader();
        List<LanGiao> cacLan = new();
        while (dong.Read())
        {
            cacLan.Add(DocLanGiao(dong));
        }

        return cacLan;
    }

    /// <summary>Ghi lần tiếp theo duy nhất khi người giao còn đúng quyền và đơn chưa thu COD.</summary>
    public int TaoLanGiao(LanGiao lan)
    {
        using var lenh = giaoDich.TaoLenhGhi("""
            INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,thoi_diem_ban_giao)
            OUTPUT INSERTED.lan_giao_id
            SELECT @don,@nguoi,@thu,N'DANG_GIAO',@luc
            WHERE EXISTS (SELECT 1 FROM dbo.DON_HANG WHERE don_hang_id=@don AND trang_thai_don IN (N'DANG_LAM',N'GIAO_THAT_BAI'))
                AND EXISTS (SELECT 1 FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
                    WHERE n.nhan_vien_id=@nguoi AND n.loai_nhan_vien=N'GIAO_HANG' AND n.trang_thai=N'ACTIVE'
                        AND a.vai_tro=N'GIAO_HANG' AND a.trang_thai=N'ACTIVE')
                AND @thu=(SELECT ISNULL(MAX(lan_thu),0)+1 FROM dbo.LAN_GIAO WHERE don_hang_id=@don)
                AND NOT EXISTS (SELECT 1 FROM dbo.LAN_GIAO WHERE don_hang_id=@don AND ket_qua_lan_giao=N'DANG_GIAO')
                AND NOT EXISTS (SELECT 1 FROM dbo.PHIEU_THU_COD p JOIN dbo.LAN_GIAO l ON l.lan_giao_id=p.lan_giao_id
                    WHERE l.don_hang_id=@don);
            """);
        lenh.Parameters.Add("@don", SqlDbType.Int).Value = lan.MaDonHang;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = lan.MaNguoiGiaoHang;
        lenh.Parameters.Add("@thu", SqlDbType.Int).Value = lan.LanThu;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = lan.ThoiDiemBanGiao;
        return lenh.ExecuteScalar() is int ma ? ma : 0;
    }

    /// <summary>Không coi mã tài khoản là mã nhân viên; xác minh cả vai trò, loại và trạng thái thật.</summary>
    public int TimNguoiGiaoTheoTaiKhoan(int maTaiKhoan)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT n.nhan_vien_id FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
            WHERE a.tai_khoan_id=@tai_khoan AND a.vai_tro=N'GIAO_HANG' AND a.trang_thai=N'ACTIVE'
                AND n.loai_nhan_vien=N'GIAO_HANG' AND n.trang_thai=N'ACTIVE';
            """, ketNoi);
        lenh.Parameters.Add("@tai_khoan", SqlDbType.Int).Value = maTaiKhoan;
        return lenh.ExecuteScalar() is int ma ? ma : 0;
    }

    /// <summary>Đọc các lần được phân công cho đúng người; không trả đơn của người khác.</summary>
    public List<LanGiao> LayTheoNguoiGiao(int maNguoiGiaoHang)
    {
        using SqlConnection ketNoi = boKetNoi.CreateConnection();
        ketNoi.Open();
        using SqlCommand lenh = new("""
            SELECT lan_giao_id,don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,ly_do_that_bai,thoi_diem_ban_giao,thoi_diem_ket_qua
            FROM dbo.LAN_GIAO WHERE giao_hang_id=@nguoi ORDER BY thoi_diem_ban_giao DESC,lan_giao_id DESC;
            """, ketNoi);
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNguoiGiaoHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        List<LanGiao> cacLan = new();
        while (dong.Read())
        {
            cacLan.Add(DocLanGiao(dong));
        }

        return cacLan;
    }

    /// <summary>Đọc bằng transaction hiện tại khi thao tác đã khóa đơn/lần giao.</summary>
    public LanGiao? TimLanGiao(int maLanGiao)
    {
        const string sql = """
            SELECT lan_giao_id,don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,ly_do_that_bai,thoi_diem_ban_giao,thoi_diem_ket_qua
            FROM dbo.LAN_GIAO WHERE lan_giao_id=@lan;
            """;
        using SqlConnection? ketNoi = giaoDich.DangThucHien ? null : boKetNoi.CreateConnection();
        ketNoi?.Open();
        using SqlCommand lenh = giaoDich.DangThucHien ? giaoDich.TaoLenhGhi(sql) : new SqlCommand(sql, ketNoi);
        lenh.Parameters.Add("@lan", SqlDbType.Int).Value = maLanGiao;
        using SqlDataReader dong = lenh.ExecuteReader();
        return dong.Read() ? DocLanGiao(dong) : null;
    }

    /// <summary>Khóa đơn trước lần giao; UC-13 cần dùng cùng thứ tự khi phân công/giao lại.</summary>
    public void KhoaLanGiao(int maLanGiao, int maNguoiGiaoHang)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            DECLARE @don INT;
            SELECT @don=don_hang_id FROM dbo.LAN_GIAO WHERE lan_giao_id=@lan AND giao_hang_id=@nguoi;
            IF @don IS NULL SELECT 0;
            ELSE BEGIN
                SELECT don_hang_id FROM dbo.DON_HANG WITH (UPDLOCK,HOLDLOCK) WHERE don_hang_id=@don;
                SELECT lan_giao_id FROM dbo.LAN_GIAO WITH (UPDLOCK,HOLDLOCK)
                    WHERE lan_giao_id=@lan AND giao_hang_id=@nguoi;
            END;
            """);
        lenh.Parameters.Add("@lan", SqlDbType.Int).Value = maLanGiao;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNguoiGiaoHang;
        using SqlDataReader dong = lenh.ExecuteReader();
        if (!dong.Read() || dong.GetInt32(0) == 0)
        {
            throw new KeyNotFoundException("Không tìm thấy lần giao được phân công cho bạn.");
        }

        // Đọc hết các result set để câu khóa lần giao cũng được thực thi trước khi trả quyền điều khiển.
        while (dong.NextResult())
        {
            while (dong.Read())
            {
                // Chỉ tiêu thụ kết quả khóa; dữ liệu nghiệp vụ đọc bằng TimLanGiao sau đó.
            }
        }
    }

    /// <summary>Chỉ ghi lần mới nhất còn đang giao, đồng thời kiểm tra thời điểm và đơn chưa kết thúc.</summary>
    public bool GhiKetQua(int maLanGiao, int maNguoiGiaoHang, string ketQua, string? lyDo, DateTime thoiDiem)
    {
        using SqlCommand lenh = giaoDich.TaoLenhGhi("""
            UPDATE l SET ket_qua_lan_giao=@kq,ly_do_that_bai=@ly_do,thoi_diem_ket_qua=@luc
            FROM dbo.LAN_GIAO l WHERE l.lan_giao_id=@lan AND l.giao_hang_id=@nguoi
                AND l.ket_qua_lan_giao=N'DANG_GIAO' AND l.thoi_diem_ket_qua IS NULL AND @luc>=l.thoi_diem_ban_giao
                AND EXISTS (SELECT 1 FROM dbo.DON_HANG d WHERE d.don_hang_id=l.don_hang_id AND d.trang_thai_don=N'DANG_GIAO')
                AND NOT EXISTS (SELECT 1 FROM dbo.LAN_GIAO moi WITH (HOLDLOCK)
                    WHERE moi.don_hang_id=l.don_hang_id AND moi.lan_thu>l.lan_thu);
            """);
        lenh.Parameters.Add("@lan", SqlDbType.Int).Value = maLanGiao;
        lenh.Parameters.Add("@nguoi", SqlDbType.Int).Value = maNguoiGiaoHang;
        lenh.Parameters.Add("@kq", SqlDbType.NVarChar, 20).Value = ketQua;
        lenh.Parameters.Add("@ly_do", SqlDbType.NVarChar, 255).Value = (object?)lyDo ?? DBNull.Value;
        lenh.Parameters.Add("@luc", SqlDbType.DateTime2).Value = thoiDiem;
        return lenh.ExecuteNonQuery() == 1;
    }

    /// <summary>Ánh xạ đúng tám thuộc tính và gắn kho dùng cho phương thức Domain.</summary>
    private LanGiao DocLanGiao(SqlDataReader dong)
    {
        return new LanGiao(this)
        {
            MaLanGiao = dong.GetInt32(0),
            MaDonHang = dong.GetInt32(1),
            MaNguoiGiaoHang = dong.GetInt32(2),
            LanThu = dong.GetInt32(3),
            KetQuaLanGiao = dong.GetString(4),
            LyDoThatBai = dong.IsDBNull(5) ? null : dong.GetString(5),
            ThoiDiemBanGiao = DateTime.SpecifyKind(dong.GetDateTime(6), DateTimeKind.Utc),
            ThoiDiemKetQua = dong.IsDBNull(7) ? null : DateTime.SpecifyKind(dong.GetDateTime(7), DateTimeKind.Utc)
        };
    }
}
