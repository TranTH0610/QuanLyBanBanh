import { guiJsonCoPhien } from '../../DungChung/KhachHttpCoPhien.js';

const duongDanGio = '/api/khach-hang/gio-hang';

/** Lấy giỏ của chủ phiên, không tạo giỏ mới chỉ để xem. */
export function layGioHang(tinHieuHuy) {
    return guiYeuCauGio('', 'GET', undefined, tinHieuHuy);
}

/** Chỉ gửi mã bánh và số lượng, không gửi giá hoặc mã khách. */
export function themBanhVaoGio(maBanh, soLuong, tinHieuHuy) {
    return guiYeuCauGio('/muc', 'POST', { maBanh, soLuong }, tinHieuHuy);
}

/** Đặt số lượng mới cho một mục trong giỏ. */
export function doiSoLuongTrongGio(maBanh, soLuong, tinHieuHuy) {
    return guiYeuCauGio('/muc/' + Number(maBanh), 'PUT', { soLuong }, tinHieuHuy);
}

/** Xóa đúng mục được xác nhận, không tác động dữ liệu bánh. */
export function xoaBanhKhoiGio(maBanh, tinHieuHuy) {
    return guiYeuCauGio('/muc/' + Number(maBanh), 'DELETE', undefined, tinHieuHuy);
}

/** Dùng HTTP có phiên chung và kiểm tra dạng dữ liệu giỏ trước khi hiển thị. */
async function guiYeuCauGio(duongDan, phuongThuc, duLieu, tinHieuHuy) {
    const gio = await guiJsonCoPhien(duongDanGio + duongDan, phuongThuc, duLieu, tinHieuHuy);
    if (!gio || !Array.isArray(gio.cacMuc) || !Number.isFinite(gio.tongTienTamTinh)
        || !Number.isSafeInteger(gio.tongSoLuong) || gio.tongSoLuong < 0) {
        throw new Error('Phản hồi giỏ hàng không hợp lệ. Vui lòng tải lại.');
    }

    return gio;
}
