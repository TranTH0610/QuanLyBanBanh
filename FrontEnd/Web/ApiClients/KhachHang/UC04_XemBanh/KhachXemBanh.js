import { guiJson } from '../../DungChung/KhachHttp.js';

/** Lấy danh sách bánh và danh mục công khai, không yêu cầu phiên đăng nhập. */
export async function layDanhSachBanh(tinHieuHuy) {
    const noiDung = await docThongTinBanh('/api/banh', tinHieuHuy);
    if (!Array.isArray(noiDung?.cacBanh) || !Array.isArray(noiDung?.cacDanhMuc)) {
        throw new Error('Danh sách bánh chưa tải được. Vui lòng thử lại.');
    }

    return noiDung;
}

/** Lấy chi tiết theo mã thật, không tra từ danh sách bánh mẫu của trình duyệt. */
export async function layChiTietBanh(maBanh, tinHieuHuy) {
    const noiDung = await docThongTinBanh('/api/banh/' + encodeURIComponent(maBanh), tinHieuHuy);
    if (!Number.isInteger(noiDung?.maBanh) || noiDung.maBanh <= 0) {
        throw new Error('Thông tin bánh chưa tải được. Vui lòng thử lại.');
    }

    return noiDung;
}

/** Dùng khách HTTP chung, giữ lỗi không khả dụng riêng với lỗi tải dữ liệu. */
async function docThongTinBanh(duongDan, tinHieuHuy) {
    const phanHoi = await guiJson(duongDan, undefined, tinHieuHuy, { phuongThuc: 'GET' });
    const noiDung = await phanHoi.json().catch(() => null);
    if (!phanHoi.ok) {
        const thongBao = phanHoi.status === 404 || phanHoi.status === 400
            ? 'Bánh hiện không khả dụng. Bạn có thể chọn bánh khác trong menu.'
            : 'Chưa thể tải thông tin bánh. Vui lòng thử lại.';
        const loi = new Error(thongBao);
        loi.maHttp = phanHoi.status;
        throw loi;
    }

    return noiDung;
}
