import { guiJson } from '../../DungChung/KhachHttp.js';

/** Gửi bộ lọc lên BackEnd; category trên URL Web mang mã danh mục, không phải tên hiển thị. */
export async function layKetQuaTimKiem(thamSo, tinHieuHuy) {
    const boLoc = new URLSearchParams({ tuKhoa: thamSo.get('q') || '' });
    const danhMuc = thamSo.get('category');
    if (danhMuc && danhMuc !== 'Tất cả bánh') {
        boLoc.set('maDanhMuc', danhMuc);
    }

    const phanHoi = await guiJson('/api/banh/tim-kiem?' + boLoc.toString(), undefined,
        tinHieuHuy, { phuongThuc: 'GET' });
    const noiDung = await phanHoi.json().catch(() => null);
    if (!phanHoi.ok) {
        const cacLoi = Object.values(noiDung?.errors || {}).flat();
        const loi = new Error(cacLoi[0] || noiDung?.title || 'Chưa thể tìm kiếm bánh. Vui lòng thử lại.');
        loi.maHttp = phanHoi.status;
        throw loi;
    }

    if (!Array.isArray(noiDung?.cacBanh) || !Array.isArray(noiDung?.cacDanhMuc)) {
        throw new Error('Kết quả tìm kiếm không hợp lệ. Vui lòng thử lại.');
    }

    return noiDung;
}
