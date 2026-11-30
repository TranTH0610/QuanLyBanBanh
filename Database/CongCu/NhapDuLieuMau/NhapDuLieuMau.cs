using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace LoViSong.Database.NhapDuLieuMau;

/// <summary>Nhập bản gộp mẫu Web/Desktop vào schema hiện có; không sửa Domain hoặc triển khai UC mới.</summary>
internal sealed class NhapDuLieuMau
{
    private readonly SqlConnection ketNoi;
    private readonly SqlTransaction giaoDich;
    private readonly string matKhauMoi;
    private readonly DateTime thoiDiemNhap = DateTime.UtcNow;
    private readonly PasswordHasher<object> boBam = new();
    private readonly Dictionary<string, int> soDongMoi = new();
    private readonly Dictionary<int, int> maBanh = new();
    private readonly Dictionary<int, HoSoDaAnhXa> maKhach = new();
    private readonly Dictionary<int, HoSoDaAnhXa> maNhanVien = new();

    /// <summary>Ánh xạ mã mẫu sang hồ sơ và tài khoản thật; không coi ID mẫu là ID database.</summary>
    private sealed record HoSoDaAnhXa(int MaHoSo, int MaTaiKhoan);

    /// <summary>Nhận kết nối/giao dịch và mật khẩu tài khoản mới từ môi trường cục bộ.</summary>
    private NhapDuLieuMau(SqlConnection ketNoiDuLieu, SqlTransaction giaoDichNhap, string matKhau)
    {
        ketNoi = ketNoiDuLieu;
        giaoDich = giaoDichNhap;
        matKhauMoi = matKhau;
    }

    /// <summary>Đọc cấu hình kín; mọi lỗi rollback. --kiem-tra chạy thử rồi rollback, không giữ dòng mới.</summary>
    public static int Main(string[] thamSo)
    {
        try
        {
            string thuMucGoc = Directory.GetCurrentDirectory();
            IConfigurationRoot cauHinh = new ConfigurationBuilder()
                .SetBasePath(Path.Combine(thuMucGoc, "BackEnd/API"))
                .AddJsonFile("appsettings.json")
                .AddJsonFile("appsettings.Local.json", optional: true)
                .AddEnvironmentVariables()
                .Build();
            string matKhau = Environment.GetEnvironmentVariable("LOVISONG_MAT_KHAU_MAU")
                ?? throw new InvalidOperationException("Cần đặt LOVISONG_MAT_KHAU_MAU cho tài khoản mẫu mới.");
            if (string.IsNullOrWhiteSpace(matKhau))
            {
                throw new InvalidOperationException("Mật khẩu mẫu không được bỏ trống.");
            }

            using JsonDocument tapDuLieu = JsonDocument.Parse(File.ReadAllText(
                Path.Combine(thuMucGoc, "Database/DuLieuMau/DuLieuDaGop.json")));
            using SqlConnection ketNoi = new(cauHinh.GetConnectionString("QuanLyBanBanh"));
            ketNoi.Open();
            using SqlTransaction giaoDich = ketNoi.BeginTransaction(IsolationLevel.Serializable);
            NhapDuLieuMau boNhap = new(ketNoi, giaoDich, matKhau);
            boNhap.NhapTatCa(tapDuLieu.RootElement);
            if (thamSo.Contains("--kiem-tra"))
            {
                giaoDich.Rollback();
                Console.WriteLine("Chạy thử đạt; đã rollback toàn bộ dòng nhập.");
            }
            else
            {
                giaoDich.Commit();
                Console.WriteLine("Đã hoàn tất giao dịch nhập dữ liệu mẫu.");
            }

            foreach (var thongKe in boNhap.soDongMoi.OrderBy(muc => muc.Key))
            {
                Console.WriteLine($"{thongKe.Key}: thêm {thongKe.Value}");
            }

            Console.WriteLine($"Tổng số dòng mới: {boNhap.soDongMoi.Values.Sum()}.");
            return 0;
        }
        catch (InvalidOperationException loi)
        {
            Console.Error.WriteLine("Chưa nhập: " + loi.Message);
            return 1;
        }
        catch (SqlException loi)
        {
            // Không in connection string, nội dung lệnh hoặc mật khẩu từ cấu hình.
            Console.Error.WriteLine($"Chưa nhập, transaction đã rollback. Mã lỗi SQL: {loi.Number}.");
            return 1;
        }
        catch (Exception loi)
        {
            Console.Error.WriteLine("Chưa nhập; kiểm tra file/cấu hình. Loại lỗi: " + loi.GetType().Name);
            return 1;
        }
    }

    /// <summary>Nhập theo thứ tự khóa ngoại; dữ liệu đã có chỉ được tham chiếu lại, không ghi đè.</summary>
    private void NhapTatCa(JsonElement duLieu)
    {
        foreach (JsonElement banh in duLieu.GetProperty("products").EnumerateArray())
        {
            NhapBanh(banh);
        }

        foreach (JsonElement khach in duLieu.GetProperty("customers").EnumerateArray())
        {
            maKhach.Add(khach.GetProperty("id").GetInt32(), NhapKhach(khach));
        }

        foreach (JsonElement nhanVien in duLieu.GetProperty("staff").EnumerateArray())
        {
            maNhanVien.Add(nhanVien.GetProperty("id").GetInt32(), NhapNhanVien(nhanVien));
        }

        foreach (JsonElement don in duLieu.GetProperty("orders").EnumerateArray())
        {
            NhapDon(don);
        }
    }

    /// <summary>Nhập danh mục/bánh/tồn; tồn mẫu là số hiện có hiện tại, không trừ lại đơn đã hoàn thành.</summary>
    private void NhapBanh(JsonElement banh)
    {
        string tenDanhMuc = banh.GetProperty("category").GetString()!;
        int maDanhMuc = TimMa("SELECT danh_muc_id FROM dbo.DANH_MUC_BANH WHERE ten_danh_muc=@ten", ("@ten", tenDanhMuc));
        if (maDanhMuc == 0)
        {
            maDanhMuc = ThemDong("DANH_MUC_BANH", """
                INSERT dbo.DANH_MUC_BANH(ten_danh_muc,mo_ta,trang_thai) OUTPUT INSERTED.danh_muc_id
                VALUES(@ten,NULL,N'ACTIVE');
                """, ("@ten", tenDanhMuc));
        }

        string tenBanh = banh.GetProperty("name").GetString()!;
        int maDaLuu = TimMa("SELECT banh_id FROM dbo.BANH WHERE ten_banh=@ten", ("@ten", tenBanh));
        if (maDaLuu == 0)
        {
            maDaLuu = ThemDong("BANH", """
                INSERT dbo.BANH(danh_muc_id,ten_banh,don_gia_hien_hanh,mo_ta,hinh_anh_url,trang_thai_ban)
                OUTPUT INSERTED.banh_id VALUES(@danh_muc,@ten,@gia,@mo_ta,@anh,N'DANG_BAN');
                """, ("@danh_muc", maDanhMuc), ("@ten", tenBanh), ("@gia", banh.GetProperty("price").GetDecimal()),
                ("@mo_ta", banh.GetProperty("description").GetString()),
                ("@anh", "/Web/Assets/images/" + banh.GetProperty("image").GetString() + ".jpg"));
            Ghi("""
                INSERT dbo.TON_BANH(banh_id,so_luong_hien_co,so_luong_dang_giu,updated_at) VALUES(@banh,@ton,0,@luc);
                """, ("@banh", maDaLuu), ("@ton", banh.GetProperty("stock").GetInt32()), ("@luc", thoiDiemNhap));
            DemDong("TON_BANH");
        }

        maBanh.Add(banh.GetProperty("id").GetInt32(), maDaLuu);
    }

    /// <summary>Gắn khách theo điện thoại/email khi đúng danh tính; không đổi tài khoản hay mật khẩu đã có.</summary>
    private HoSoDaAnhXa NhapKhach(JsonElement khach)
    {
        string hoTen = khach.GetProperty("name").GetString()!;
        string dienThoai = khach.GetProperty("phone").GetString()!;
        string? email = khach.GetProperty("email").GetString();
        using SqlCommand lenh = TaoLenh("""
            SELECT khach_hang_id,tai_khoan_id,ho_ten,so_dien_thoai,email FROM dbo.KHACH_HANG
            WHERE so_dien_thoai=@sdt OR (@email IS NOT NULL AND email=@email);
            """, ("@sdt", dienThoai), ("@email", email));
        HoSoDaAnhXa? hoSo = null;
        using (SqlDataReader dong = lenh.ExecuteReader())
        {
            if (dong.Read())
            {
                if (dong.GetString(2) != hoTen || dong.GetString(3) != dienThoai
                    || (dong.IsDBNull(4) ? null : dong.GetString(4)) != email)
                {
                    throw new InvalidOperationException("Khách mẫu trùng liên hệ nhưng khác hồ sơ. Cần đối chiếu trước khi nhập.");
                }

                hoSo = new HoSoDaAnhXa(dong.GetInt32(0), dong.GetInt32(1));
            }
        }

        if (hoSo is null)
        {
            int maTaiKhoan = TaoTaiKhoan("khachhang" + khach.GetProperty("id").GetInt32().ToString("00"), "KHACH_HANG");
            int maHoSo = ThemDong("KHACH_HANG", """
                INSERT dbo.KHACH_HANG(tai_khoan_id,ho_ten,so_dien_thoai,email,trang_thai) OUTPUT INSERTED.khach_hang_id
                VALUES(@tai_khoan,@ten,@sdt,@email,N'NORMAL');
                """, ("@tai_khoan", maTaiKhoan), ("@ten", hoTen), ("@sdt", dienThoai), ("@email", email));
            hoSo = new HoSoDaAnhXa(maHoSo, maTaiKhoan);
        }

        int soDiaChi = TimMa("SELECT COUNT(*) FROM dbo.DIA_CHI_GIAO WHERE khach_hang_id=@khach", ("@khach", hoSo.MaHoSo));
        if (soDiaChi == 0)
        {
            ThemDong("DIA_CHI_GIAO", """
                INSERT dbo.DIA_CHI_GIAO(khach_hang_id,nguoi_nhan,so_dien_thoai_nhan,dia_chi_day_du,la_mac_dinh)
                OUTPUT INSERTED.dia_chi_id VALUES(@khach,@ten,@sdt,@dia_chi,1);
                """, ("@khach", hoSo.MaHoSo), ("@ten", hoTen), ("@sdt", dienThoai),
                ("@dia_chi", khach.GetProperty("address").GetString()));
        }

        return hoSo;
    }

    /// <summary>Nhập nhân viên và người giao; tài khoản trùng khác danh tính làm dừng toàn bộ lần nhập.</summary>
    private HoSoDaAnhXa NhapNhanVien(JsonElement nhanVien)
    {
        string tenDangNhap = nhanVien.GetProperty("username").GetString()!;
        string hoTen = nhanVien.GetProperty("name").GetString()!;
        string dienThoai = nhanVien.GetProperty("phone").GetString()!;
        string vaiTro = nhanVien.GetProperty("role").GetString()!;
        using SqlCommand lenh = TaoLenh("""
            SELECT n.nhan_vien_id,n.tai_khoan_id,n.ho_ten,n.so_dien_thoai,a.ten_dang_nhap,a.vai_tro
            FROM dbo.NHAN_VIEN n JOIN dbo.TAI_KHOAN a ON a.tai_khoan_id=n.tai_khoan_id
            WHERE n.so_dien_thoai=@sdt OR a.ten_dang_nhap=@ten_dang_nhap;
            """, ("@sdt", dienThoai), ("@ten_dang_nhap", tenDangNhap));
        using (SqlDataReader dong = lenh.ExecuteReader())
        {
            if (dong.Read())
            {
                if (dong.GetString(2) != hoTen || dong.GetString(3) != dienThoai
                    || dong.GetString(4) != tenDangNhap || dong.GetString(5) != vaiTro)
                {
                    throw new InvalidOperationException("Nhân viên mẫu trùng dữ liệu nhưng khác danh tính/vai trò.");
                }

                return new HoSoDaAnhXa(dong.GetInt32(0), dong.GetInt32(1));
            }
        }

        int maTaiKhoan = TaoTaiKhoan(tenDangNhap, vaiTro);
        int maHoSo = ThemDong("NHAN_VIEN", """
            INSERT dbo.NHAN_VIEN(tai_khoan_id,ho_ten,loai_nhan_vien,so_dien_thoai,trang_thai)
            OUTPUT INSERTED.nhan_vien_id VALUES(@tai_khoan,@ten,@loai,@sdt,N'ACTIVE');
            """, ("@tai_khoan", maTaiKhoan), ("@ten", hoTen),
            ("@loai", vaiTro == "GIAO_HANG" ? "GIAO_HANG" : "CUA_HANG"), ("@sdt", dienThoai));
        return new HoSoDaAnhXa(maHoSo, maTaiKhoan);
    }

    /// <summary>Tạo tài khoản với hash IdentityV3; cấm chiếm tên đăng nhập đã có chưa ánh xạ đúng hồ sơ.</summary>
    private int TaoTaiKhoan(string tenDangNhap, string vaiTro)
    {
        if (TimMa("SELECT tai_khoan_id FROM dbo.TAI_KHOAN WHERE ten_dang_nhap=@ten", ("@ten", tenDangNhap)) != 0)
        {
            throw new InvalidOperationException("Tên đăng nhập mẫu đã tồn tại nhưng chưa khớp hồ sơ: " + tenDangNhap);
        }

        string matKhauBam = boBam.HashPassword(new object(), matKhauMoi);
        return ThemDong("TAI_KHOAN", """
            INSERT dbo.TAI_KHOAN(ten_dang_nhap,mat_khau_bam,vai_tro,trang_thai,created_at)
            OUTPUT INSERTED.tai_khoan_id VALUES(@ten,@bam,@vai_tro,N'ACTIVE',@luc);
            """, ("@ten", tenDangNhap), ("@bam", matKhauBam), ("@vai_tro", vaiTro), ("@luc", thoiDiemNhap));
    }

    /// <summary>Nhập snapshot và lịch sử đơn một lần; chỉ đơn mới chưa kết thúc mới cộng lượng giữ.</summary>
    private void NhapDon(JsonElement don)
    {
        string maDon = don.GetProperty("code").GetString()!;
        HoSoDaAnhXa khach = maKhach[don.GetProperty("customerId").GetInt32()];
        if (TimMa("SELECT don_hang_id FROM dbo.DON_HANG WHERE ma_don=@ma", ("@ma", maDon)) != 0)
        {
            if (TimMa("SELECT don_hang_id FROM dbo.DON_HANG WHERE ma_don=@ma AND khach_hang_id=@khach",
                ("@ma", maDon), ("@khach", khach.MaHoSo)) == 0)
            {
                throw new InvalidOperationException("Mã đơn mẫu đã thuộc khách khác: " + maDon);
            }

            // Chạy lại không khôi phục trạng thái/tồn của đơn đã được người dùng xử lý.
            return;
        }

        string trangThai = don.GetProperty("status").GetString()!;
        decimal phi = don.GetProperty("fee").GetDecimal();
        decimal tong = phi + don.GetProperty("items").EnumerateArray().Sum(muc =>
            muc.GetProperty("price").GetDecimal() * muc.GetProperty("qty").GetInt32());
        if (tong != don.GetProperty("total").GetDecimal())
        {
            throw new InvalidOperationException("Tổng COD mẫu không khớp chi tiết: " + maDon);
        }

        int maDonHang = ThemDong("DON_HANG", """
            INSERT dbo.DON_HANG(ma_don,khach_hang_id,trang_thai_don,nguoi_nhan,so_dien_thoai_nhan,
                dia_chi_giao_snapshot,ghi_chu,phi_giao_hang,tong_cod,created_at)
            OUTPUT INSERTED.don_hang_id VALUES(@ma,@khach,@tt,@nguoi,@sdt,@dia_chi,@ghi_chu,@phi,@tong,@luc);
            """, ("@ma", maDon), ("@khach", khach.MaHoSo), ("@tt", trangThai),
            ("@nguoi", don.GetProperty("recipient").GetString()), ("@sdt", don.GetProperty("phone").GetString()),
            ("@dia_chi", don.GetProperty("address").GetString()), ("@ghi_chu", don.GetProperty("note").GetString()),
            ("@phi", phi), ("@tong", tong), ("@luc", don.GetProperty("created").GetDateTime().ToUniversalTime()));
        foreach (JsonElement muc in don.GetProperty("items").EnumerateArray())
        {
            NhapChiTiet(maDonHang, muc, trangThai);
        }

        string? truoc = null;
        foreach (JsonElement suKien in don.GetProperty("history").EnumerateArray())
        {
            string den = suKien.GetProperty("status").GetString()!;
            if (den == truoc)
            {
                continue;
            }

            Ghi("""
                INSERT dbo.LICH_SU_DON(don_hang_id,trang_thai_tu,trang_thai_den,thoi_diem_chuyen,nguoi_thuc_hien_fk,ghi_chu)
                VALUES(@don,@tu,@den,@luc,@nguoi,@ghi_chu);
                """, ("@don", maDonHang), ("@tu", truoc), ("@den", den),
                ("@luc", suKien.GetProperty("at").GetDateTime().ToUniversalTime()),
                ("@nguoi", truoc is null ? khach.MaTaiKhoan : null),
                ("@ghi_chu", "Nhập dữ liệu mẫu cũ: " + suKien.GetProperty("note").GetString()));
            DemDong("LICH_SU_DON");
            truoc = den;
        }

        if (don.GetProperty("driverId").ValueKind == JsonValueKind.Number)
        {
            NhapGiaoVaCOD(maDonHang, don, tong);
        }
    }

    /// <summary>Giữ nguyên tên/giá/lượng snapshot; tăng lượng giữ đúng một lần cho đơn còn hiệu lực.</summary>
    private void NhapChiTiet(int maDonHang, JsonElement muc, string trangThai)
    {
        int ma = maBanh[muc.GetProperty("productId").GetInt32()];
        int soLuong = muc.GetProperty("qty").GetInt32();
        decimal gia = muc.GetProperty("price").GetDecimal();
        Ghi("""
            INSERT dbo.CHI_TIET_DON(don_hang_id,banh_id,ten_banh_dat,don_gia_dat,so_luong_dat,thanh_tien)
            VALUES(@don,@banh,@ten,@gia,@luong,@tien);
            """, ("@don", maDonHang), ("@banh", ma), ("@ten", muc.GetProperty("name").GetString()),
            ("@gia", gia), ("@luong", soLuong), ("@tien", gia * soLuong));
        DemDong("CHI_TIET_DON");
        if (trangThai is not ("HOAN_THANH" or "DA_HUY" or "TU_CHOI"))
        {
            int soDong = Ghi("""
                UPDATE dbo.TON_BANH SET so_luong_dang_giu=so_luong_dang_giu+@luong,updated_at=@luc
                WHERE banh_id=@banh AND so_luong_dang_giu+@luong<=so_luong_hien_co;
                """, ("@luong", soLuong), ("@banh", ma), ("@luc", thoiDiemNhap));
            if (soDong != 1)
            {
                throw new InvalidOperationException("Tồn hiện tại không đủ để nhập lượng giữ của đơn mẫu.");
            }
        }
    }

    /// <summary>Điền thông tin thiếu theo quyết định người dùng; chỉ đơn hoàn thành có phiếu thu COD.</summary>
    private void NhapGiaoVaCOD(int maDonHang, JsonElement don, decimal tong)
    {
        string trangThai = don.GetProperty("status").GetString()!;
        HoSoDaAnhXa nguoiGiao = maNhanVien[don.GetProperty("driverId").GetInt32()];
        string ketQua = trangThai == "HOAN_THANH" ? "THANH_CONG" : trangThai == "GIAO_THAT_BAI" ? "THAT_BAI" : "DANG_GIAO";
        // Với đơn hoàn thành, mốc thu COD gốc là mốc dùng để bổ sung thời gian giao bị thiếu.
        DateTime thoiDiemGiao = trangThai == "HOAN_THANH"
            ? don.GetProperty("receipt").GetProperty("at").GetDateTime().ToUniversalTime()
            : thoiDiemNhap;
        int maLanGiao = ThemDong("LAN_GIAO", """
            INSERT dbo.LAN_GIAO(don_hang_id,giao_hang_id,lan_thu,ket_qua_lan_giao,ly_do_that_bai,thoi_diem_ban_giao,thoi_diem_ket_qua)
            OUTPUT INSERTED.lan_giao_id VALUES(@don,@giao,@lan,@kq,@ly_do,@luc,@ket_qua);
            """, ("@don", maDonHang), ("@giao", nguoiGiao.MaHoSo), ("@lan", don.GetProperty("attempt").GetInt32()),
            ("@kq", ketQua), ("@ly_do", ketQua == "THAT_BAI" ? "Nhập dữ liệu mẫu cũ: không có lý do gốc" : null),
            ("@luc", thoiDiemGiao), ("@ket_qua", ketQua == "DANG_GIAO" ? null : thoiDiemGiao));
        if (trangThai != "HOAN_THANH")
        {
            return;
        }

        JsonElement phieu = don.GetProperty("receipt");
        decimal soTien = phieu.GetProperty("amount").GetDecimal();
        if (soTien != tong)
        {
            throw new InvalidOperationException("Phiếu thu mẫu khác tổng COD.");
        }

        int maPhieu = ThemDong("PHIEU_THU_COD", """
            INSERT dbo.PHIEU_THU_COD(lan_giao_id,so_tien_thu,thoi_diem_thu,nguoi_giao_xac_nhan)
            OUTPUT INSERTED.phieu_thu_id VALUES(@lan,@tien,@luc,@giao);
            """, ("@lan", maLanGiao), ("@tien", soTien),
            ("@luc", phieu.GetProperty("at").GetDateTime().ToUniversalTime()), ("@giao", nguoiGiao.MaHoSo));
        if (phieu.GetProperty("handed").ValueKind != JsonValueKind.Number)
        {
            return;
        }

        decimal banGiao = phieu.GetProperty("handed").GetDecimal();
        string ketQuaDoiSoat = banGiao == soTien ? "DU_TIEN" : banGiao < soTien ? "THIEU_TIEN" : "THUA_TIEN";
        ThemDong("DOI_SOAT_COD", """
            INSERT dbo.DOI_SOAT_COD(phieu_thu_id,so_tien_ban_giao,ket_qua_doi_soat,huong_xu_ly,thoi_diem_doi_soat,nguoi_doi_soat_id)
            OUTPUT INSERTED.doi_soat_id VALUES(@phieu,@tien,@kq,@huong,@luc,@nguoi);
            """, ("@phieu", maPhieu), ("@tien", banGiao), ("@kq", ketQuaDoiSoat),
            ("@huong", "Nhập dữ liệu mẫu cũ. " + phieu.GetProperty("note").GetString()),
            ("@luc", thoiDiemNhap), ("@nguoi", maNhanVien[2].MaHoSo));
    }

    /// <summary>Tạo lệnh có tham số, dùng cùng transaction và miền tiền DECIMAL(14,2).</summary>
    private SqlCommand TaoLenh(string sql, params (string Ten, object? GiaTri)[] cacThamSo)
    {
        SqlCommand lenh = new(sql, ketNoi, giaoDich);
        foreach (var thamSo in cacThamSo)
        {
            SqlParameter giaTri = lenh.Parameters.AddWithValue(thamSo.Ten, thamSo.GiaTri ?? DBNull.Value);
            if (thamSo.GiaTri is decimal)
            {
                giaTri.SqlDbType = SqlDbType.Decimal;
                giaTri.Precision = 14;
                giaTri.Scale = 2;
            }
        }

        return lenh;
    }

    /// <summary>Đọc một định danh hoặc số đếm; không tìm thấy trả 0.</summary>
    private int TimMa(string sql, params (string Ten, object? GiaTri)[] cacThamSo)
    {
        using SqlCommand lenh = TaoLenh(sql, cacThamSo);
        object? ketQua = lenh.ExecuteScalar();
        return ketQua is null or DBNull ? 0 : Convert.ToInt32(ketQua);
    }

    /// <summary>Thêm một dòng trả IDENTITY thật và đếm bản ghi mới.</summary>
    private int ThemDong(string bang, string sql, params (string Ten, object? GiaTri)[] cacThamSo)
    {
        int ma = TimMa(sql, cacThamSo);
        DemDong(bang);
        return ma;
    }

    /// <summary>Thực hiện câu ghi trong cùng transaction, trả số dòng bị tác động.</summary>
    private int Ghi(string sql, params (string Ten, object? GiaTri)[] cacThamSo)
    {
        using SqlCommand lenh = TaoLenh(sql, cacThamSo);
        return lenh.ExecuteNonQuery();
    }

    /// <summary>Thống kê số dòng nhập để kiểm tra chạy lại không tạo bản sao.</summary>
    private void DemDong(string bang)
    {
        soDongMoi[bang] = soDongMoi.GetValueOrDefault(bang) + 1;
    }
}
