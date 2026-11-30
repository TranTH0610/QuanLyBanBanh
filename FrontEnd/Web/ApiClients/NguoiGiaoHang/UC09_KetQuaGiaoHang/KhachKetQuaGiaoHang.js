import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

const duongDan = '/api/nguoi-giao-hang/lan-giao';

/** Đọc các lần giao được phân công theo phiên API. */
export function layCacLanGiao(tinHieu) {
    return guiJsonCoPhien(duongDan, 'GET', undefined, tinHieu, 'GIAO_HANG');
}

/** Tải lại chi tiết thuộc quyền trước khi mở thao tác. */
export function layLanGiao(maLan, tinHieu) {
    return guiJsonCoPhien(duongDan + '/' + encodeURIComponent(maLan), 'GET', undefined, tinHieu, 'GIAO_HANG');
}

/** Gửi số tiền thực thu và xác nhận thực tế, không nhận mã người giao từ form. */
export function guiGiaoThanhCong(maLan, duLieu, tinHieu) {
    return guiJsonCoPhien(duongDan + '/' + encodeURIComponent(maLan) + '/thanh-cong', 'POST', duLieu, tinHieu, 'GIAO_HANG');
}

/** Gửi lý do thất bại; không sửa tồn hoặc COD trên trình duyệt. */
export function guiGiaoThatBai(maLan, lyDo, tinHieu) {
    return guiJsonCoPhien(duongDan + '/' + encodeURIComponent(maLan) + '/that-bai', 'POST', { lyDo }, tinHieu, 'GIAO_HANG');
}
