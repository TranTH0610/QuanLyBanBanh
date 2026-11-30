import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

const duongDanHoSo = '/api/khach-hang/thong-tin-ca-nhan';

/** Lấy hồ sơ thật của phiên khách hàng hiện tại. */
export function layThongTinCaNhan(tinHieuHuy) {
    return guiYeuCauHoSo('', 'GET', undefined, tinHieuHuy);
}

/** Lưu liên hệ; không gửi mã khách hàng, tài khoản hoặc trạng thái từ trình duyệt. */
export function capNhatThongTinCaNhan(thongTin, tinHieuHuy) {
    return guiYeuCauHoSo('', 'PUT', thongTin, tinHieuHuy);
}

/** Thêm địa chỉ hoặc sửa địa chỉ được chọn, luôn kiểm tra chủ sở hữu tại BackEnd. */
export function luuDiaChiGiao(maDiaChi, diaChi, tinHieuHuy) {
    const duongDan = maDiaChi ? '/dia-chi/' + Number(maDiaChi) : '/dia-chi';
    return guiYeuCauHoSo(duongDan, maDiaChi ? 'PUT' : 'POST', diaChi, tinHieuHuy);
}

/** Dùng khách HTTP chung cho UC-03 và xử lý phiên hết hạn một lần tại đây. */
async function guiYeuCauHoSo(duongDan, phuongThuc, duLieu, tinHieuHuy) {
    const noiDung = await guiJsonCoPhien(duongDanHoSo + duongDan, phuongThuc, duLieu, tinHieuHuy);
    if (!noiDung || !Number.isInteger(noiDung.maKhachHang) || !Array.isArray(noiDung.cacDiaChi)) {
        throw new Error('Phản hồi hồ sơ không hợp lệ. Vui lòng tải lại.');
    }

    return noiDung;
}
