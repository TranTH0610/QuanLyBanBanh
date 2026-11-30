namespace LoViSong.Domain;

/// <summary>Sáu thuộc tính và hành vi tạo/tính dòng theo mục 4.3.13 của sơ đồ lớp.</summary>
public sealed class ChiTietDon
{
    private readonly IKhoChiTietDon khoChiTiet;
    public int MaDonHang { get; set; }
    public int MaBanh { get; set; }
    public string TenBanhLucDat { get; set; } = string.Empty;
    public decimal DonGiaLucDat { get; set; }
    public int SoLuongDat { get; set; }
    public decimal ThanhTien { get; set; }

    /// <summary>Nhận kho dùng chung để giữ thuộc tính và hành vi trong cùng lớp.</summary>
    public ChiTietDon(IKhoChiTietDon khoLuuTru)
    {
        khoChiTiet = khoLuuTru;
    }

    /// <summary>UC-12.3: lấy các dòng thực bán theo thời điểm thu đủ COD đã được chốt.</summary>
    public List<ChiTietDon> LayChiTietDaBan(DateTime tuNgay, DateTime denNgay)
    {
        if (tuNgay > denNgay)
        {
            throw new ArgumentException("Ngày bắt đầu không được sau ngày kết thúc.");
        }

        return khoChiTiet.LayChiTietDaBan(tuNgay, denNgay);
    }

    /// <summary>UC-12.3: cộng lượng theo mã bánh, xếp giảm dần và lấy số kết quả yêu cầu.</summary>
    public Dictionary<int, int> ThongKeBanChay(DateTime tuNgay, DateTime denNgay, int soKetQua)
    {
        if (soKetQua <= 0)
        {
            throw new ArgumentException("Số kết quả phải lớn hơn 0.");
        }

        List<ChiTietDon> cacDong = LayChiTietDaBan(tuNgay, denNgay);
        Dictionary<int, int> tongSoLuong = new();
        foreach (ChiTietDon dong in cacDong)
        {
            tongSoLuong.TryGetValue(dong.MaBanh, out int soLuong);
            tongSoLuong[dong.MaBanh] = checked(soLuong + dong.SoLuongDat);
        }

        List<KeyValuePair<int, int>> thuTuBan = new(tongSoLuong);
        thuTuBan.Sort(delegate (KeyValuePair<int, int> banhThuNhat, KeyValuePair<int, int> banhThuHai)
        {
            int soSanh = banhThuHai.Value.CompareTo(banhThuNhat.Value);
            return soSanh != 0 ? soSanh : banhThuNhat.Key.CompareTo(banhThuHai.Key);
        });
        Dictionary<int, int> ketQua = new();
        foreach (var muc in thuTuBan)
        {
            if (ketQua.Count == soKetQua)
            {
                break;
            }

            ketQua.Add(muc.Key, muc.Value);
        }

        return ketQua;
    }

    /// <summary>Đọc snapshot chi tiết của đơn đã được BLL kiểm tra quyền sở hữu.</summary>
    public List<ChiTietDon> LayTheoDon(int maDonHang)
    {
        if (maDonHang <= 0)
        {
            throw new ArgumentException("Mã đơn hàng không hợp lệ.");
        }

        return khoChiTiet.DocKetQua(maDonHang, false);
    }

    /// <summary>Tạo snapshot tên/giá hiện hành; không liên kết động với thông tin bánh về sau.</summary>
    public ChiTietDon TaoChiTiet(int maDonHang, int maBanh, string tenBanhLucDat, decimal donGiaLucDat, int soLuongDat)
    {
        if (maDonHang <= 0 || maBanh <= 0 || string.IsNullOrWhiteSpace(tenBanhLucDat)
            || tenBanhLucDat.Length > 150 || donGiaLucDat <= 0 || soLuongDat <= 0)
        {
            throw new ArgumentException("Chi tiết đơn không hợp lệ.");
        }

        ChiTietDon chiTiet = new ChiTietDon(khoChiTiet)
        {
            MaDonHang = maDonHang,
            MaBanh = maBanh,
            TenBanhLucDat = tenBanhLucDat,
            DonGiaLucDat = donGiaLucDat,
            SoLuongDat = soLuongDat
        };
        chiTiet.ThanhTien = chiTiet.TinhThanhTien();
        khoChiTiet.TaoChiTiet(chiTiet);
        return chiTiet;
    }

    /// <summary>Tính tiền dòng và chặn vượt giới hạn DECIMAL(14,2) trước khi lưu.</summary>
    public decimal TinhThanhTien()
    {
        decimal thanhTien = SoLuongDat * DonGiaLucDat;
        if (thanhTien > 999999999999.99m)
        {
            throw new InvalidOperationException("Thành tiền vượt giới hạn cho phép.");
        }

        return thanhTien;
    }
}
