import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

/** Nhân viên chỉ đọc tồn bằng phiên của tab hiện tại. */
export function traCuuTon(thamSo, tinHieu) {
    return guiJsonCoPhien('/api/quan-ly-banh?' + thamSo, 'GET', undefined, tinHieu, 'NHAN_VIEN');
}
