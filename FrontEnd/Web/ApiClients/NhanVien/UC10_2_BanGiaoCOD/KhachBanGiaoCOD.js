import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

/** Ghi số tiền cửa hàng đã kiểm đếm; không gửi danh tính người nhận từ giao diện. */
export function banGiaoCOD(maPhieu, duLieu, tinHieu) {
    return guiJsonCoPhien('/api/nhan-vien/ban-giao-cod/' + maPhieu, 'POST', duLieu, tinHieu, 'NHAN_VIEN');
}
