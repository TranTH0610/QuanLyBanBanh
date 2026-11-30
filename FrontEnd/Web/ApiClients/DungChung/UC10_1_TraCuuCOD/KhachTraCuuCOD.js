import { guiJsonCoPhien } from '../KhachHttpCoPhien.js';

/** Tra cứu COD theo bộ lọc; quyền thực tế được API kiểm tra lại. */
export function traCuuCOD(boLoc, tinHieu) {
    return guiJsonCoPhien('/api/doi-soat-cod?' + new URLSearchParams(boLoc), 'GET', undefined, tinHieu, 'NHAN_VIEN');
}

/** Đọc mới khoản COD trước khi ghi nhận bàn giao. */
export function xemKhoanCOD(maPhieu, tinHieu) {
    return guiJsonCoPhien('/api/doi-soat-cod/' + maPhieu, 'GET', undefined, tinHieu, 'NHAN_VIEN');
}
