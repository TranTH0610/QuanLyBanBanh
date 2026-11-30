import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

const duongDan = '/api/khach-hang/don-hang';

/** Đọc danh sách đơn của khách trong phiên hiện tại. */
export function layDanhSachDon(tinHieuHuy) {
    return guiJsonCoPhien(duongDan, 'GET', undefined, tinHieuHuy);
}

/** Đọc snapshot và lịch sử sau khi BackEnd xác nhận chủ đơn. */
export function layChiTietDon(maDon, tinHieuHuy) {
    return guiJsonCoPhien(duongDan + '/' + encodeURIComponent(maDon), 'GET', undefined, tinHieuHuy);
}

/** Chỉ gửi lý do; chủ đơn và quyền hủy được kiểm tra ở BackEnd. */
export function guiHuyDon(maDon, lyDo, tinHieuHuy) {
    return guiJsonCoPhien(duongDan + '/' + encodeURIComponent(maDon) + '/huy', 'POST', { lyDo }, tinHieuHuy);
}
