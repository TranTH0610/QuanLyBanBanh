import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

/** Đọc danh sách hoặc hồ sơ bằng phiên nhân viên của tab hiện tại. */
export function docKhachHang(duongDan, tinHieu) {
    return guiJsonCoPhien('/api/quan-ly-khach-hang' + duongDan, 'GET', undefined, tinHieu, 'NHAN_VIEN');
}
