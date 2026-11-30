import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

const duongDan = '/api/khach-hang/dat-banh';

/** Đọc giá hiện hành/phí giao và mã xác nhận, không giữ hàng. */
export function xemTruocDatBanh(tinHieuHuy) {
    return guiJsonCoPhien(duongDan + '/xem-truoc', 'GET', undefined, tinHieuHuy);
}

/** Chỉ gửi người nhận và mã xác nhận; không gửi tổng tiền, phí hoặc chủ đơn. */
export function guiDatBanh(yeuCau, tinHieuHuy) {
    return guiJsonCoPhien(duongDan, 'POST', yeuCau, tinHieuHuy);
}

/** Tải lại trang xác nhận của đúng khách đang đăng nhập. */
export function layKetQuaDatBanh(maDon, tinHieuHuy) {
    return guiJsonCoPhien(duongDan + '/ket-qua/' + encodeURIComponent(maDon), 'GET', undefined, tinHieuHuy);
}
