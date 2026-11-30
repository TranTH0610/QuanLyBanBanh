import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

/** Đọc dữ liệu UC-13 bằng phiên nhân viên hiện tại. */
export function docDuLieuDon(duongDan, tinHieu) {
    return guiJsonCoPhien('/api/nhan-vien/don-hang' + duongDan, 'GET', undefined, tinHieu, 'NHAN_VIEN');
}

/** Gửi thao tác xử lý; danh tính và trạng thái hợp lệ do BackEnd xác minh. */
export function guiXuLyDon(maDon, thaoTac, duLieu, tinHieu) {
    return guiJsonCoPhien(`/api/nhan-vien/don-hang/${maDon}/${thaoTac}`, 'POST', duLieu, tinHieu, 'NHAN_VIEN');
}
