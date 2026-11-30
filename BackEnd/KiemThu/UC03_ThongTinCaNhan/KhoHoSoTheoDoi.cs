using LoViSong.BLL.KhachHang.UC03_ThongTinCaNhan;
using LoViSong.DAL;
using LoViSong.DAL.Repositories;
using LoViSong.Domain;
using HoSoKhachHang = LoViSong.Domain.KhachHang;

namespace LoViSong.KiemThu.UC03_ThongTinCaNhan;

/// <summary>Ghi nhận thứ tự gọi và chèn lỗi bước địa chỉ; dữ liệu và rollback vẫn chạy trên SQL Server thật.</summary>
internal sealed class KhoHoSoTheoDoi : IKhoKhachHang, IKhoDiaChiGiao, IGiaoDichDuLieu
{
    private readonly GiaoDichDuLieu giaoDich;
    private readonly KhoKhachHang khoKhach;
    private readonly KhoDiaChiGiao khoDiaChi;
    public List<string> CacLoiGoi { get; } = new();
    public bool GiaLapLoiDiaChi { get; set; }

    /// <summary>Dùng cùng một giao dịch thật cho cả hai kho, không đổi schema hoặc tạo trigger.</summary>
    public KhoHoSoTheoDoi(string ketNoi)
    {
        SqlConnectionFactory boKetNoi = new(ketNoi);
        giaoDich = new GiaoDichDuLieu(boKetNoi);
        khoKhach = new KhoKhachHang(boKetNoi, giaoDich);
        khoDiaChi = new KhoDiaChiGiao(boKetNoi, giaoDich);
    }

    /// <summary>Tạo BLL với Domain được gắn kho theo dõi.</summary>
    public DichVuThongTinCaNhan TaoDichVu()
    {
        return new DichVuThongTinCaNhan(new HoSoKhachHang(this), new DiaChiGiao(this), this);
    }

    /// <summary>Ghi nhận bắt đầu/kết thúc; kho thật thực hiện commit hoặc rollback.</summary>
    public T ThucHien<T>(Func<T> thaoTac)
    {
        CacLoiGoi.Add("BatDau");
        try
        {
            T ketQua = giaoDich.ThucHien(thaoTac);
            CacLoiGoi.Add("Commit");
            return ketQua;
        }
        catch
        {
            CacLoiGoi.Add("Rollback");
            throw;
        }
    }

    /// <summary>Đọc hồ sơ thật và giữ kho theo dõi khi Domain gọi cập nhật.</summary>
    public HoSoKhachHang? TimTheoTaiKhoan(int maTaiKhoan)
    {
        CacLoiGoi.Add("TimTheoTaiKhoan");
        HoSoKhachHang? hoSo = khoKhach.TimTheoTaiKhoan(maTaiKhoan);
        if (hoSo is null)
        {
            return null;
        }

        return new HoSoKhachHang(this)
        {
            MaKhachHang = hoSo.MaKhachHang,
            MaTaiKhoan = hoSo.MaTaiKhoan,
            HoTen = hoSo.HoTen,
            SoDienThoai = hoSo.SoDienThoai,
            Email = hoSo.Email,
            TrangThai = hoSo.TrangThai
        };
    }

    /// <summary>Chuyển tiếp tìm kiếm để giữ tương thích hợp đồng kho dùng chung UC-14.</summary>
    public List<HoSoKhachHang> TimKiem(string tuKhoa)
    {
        return khoKhach.TimKiem(tuKhoa);
    }

    /// <summary>Ghi liên hệ thật trong transaction trước khi tới bước địa chỉ.</summary>
    public void CapNhatLienHe(int maKhachHang, string hoTen, string soDienThoai, string? email)
    {
        CacLoiGoi.Add("CapNhatLienHe");
        khoKhach.CapNhatLienHe(maKhachHang, hoTen, soDienThoai, email);
    }

    /// <summary>Đọc địa chỉ thật và gắn kho theo dõi cho từng đối tượng trả về.</summary>
    public List<DiaChiGiao> LayTheoKhach(int maKhachHang)
    {
        CacLoiGoi.Add("LayTheoKhach");
        return khoDiaChi.LayTheoKhach(maKhachHang).Select(diaChi => new DiaChiGiao(this)
        {
            MaDiaChi = diaChi.MaDiaChi,
            MaKhachHang = diaChi.MaKhachHang,
            NguoiNhan = diaChi.NguoiNhan,
            SoDienThoaiNhan = diaChi.SoDienThoaiNhan,
            DiaChiDayDu = diaChi.DiaChiDayDu,
            LaMacDinh = diaChi.LaMacDinh
        }).ToList();
    }

    /// <summary>Chèn lỗi đúng trước lệnh ghi thứ hai để kiểm tra hoàn tác lệnh ghi liên hệ đã chạy.</summary>
    public void CapNhatDiaChi(int maDiaChi, int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu)
    {
        CacLoiGoi.Add("CapNhatDiaChi");
        if (GiaLapLoiDiaChi)
        {
            throw new InvalidOperationException("Lỗi địa chỉ dùng để kiểm tra rollback.");
        }

        khoDiaChi.CapNhatDiaChi(maDiaChi, maKhachHang, nguoiNhan, soDienThoaiNhan, diaChiDayDu);
    }

    /// <summary>Chuyển tiếp kiểm tra liên hệ, không đổi quy tắc kho thật.</summary>
    public bool KiemTraTrungLienHe(string? email, string soDienThoai)
    {
        return khoKhach.KiemTraTrungLienHe(email, soDienThoai);
    }

    /// <summary>Trường hợp này không tạo hồ sơ qua kho theo dõi.</summary>
    public HoSoKhachHang TaoHoSo(int maTaiKhoan, string hoTen, string soDienThoai, string? email)
    {
        throw new NotSupportedException();
    }

    /// <summary>Trường hợp này chuẩn bị địa chỉ qua API trước khi ghi nhận sequence.</summary>
    public DiaChiGiao TaoDiaChi(int maKhachHang, string nguoiNhan, string soDienThoaiNhan, string diaChiDayDu)
    {
        throw new NotSupportedException();
    }

    /// <summary>Giữ cách đặt mặc định của kho thật.</summary>
    public void DatLamMacDinh(int maDiaChi, int maKhachHang)
    {
        khoDiaChi.DatLamMacDinh(maDiaChi, maKhachHang);
    }
}
