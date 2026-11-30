import { guiJson } from './KhachHttp.js';
import { layPhienDangNhap, xoaPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';

/** Gửi JSON của khách đăng nhập; dùng chung xử lý lỗi và hết phiên cho các UC. */
export async function guiJsonCoPhien(duongDan, phuongThuc, duLieu, tinHieuHuy) {
    const phien = layPhienDangNhap();
    if (!phien || phien.vaiTro !== 'KHACH_HANG') {
        throw new Error('Vui lòng đăng nhập bằng tài khoản khách hàng.');
    }

    const phanHoi = await guiJson(duongDan, duLieu, tinHieuHuy, {
        phuongThuc,
        maTruyCap: phien.maTruyCap
    });
    if (phanHoi.status === 401) {
        // Phản hồi cũ không được xóa phiên mới nếu người dùng đã đổi tài khoản.
        if (layPhienDangNhap()?.maTruyCap === phien.maTruyCap) {
            xoaPhienDangNhap();
            window.dispatchEvent(new Event('lvs:het-phien'));
        }

        throw new Error('Phiên đã hết hạn. Vui lòng đăng nhập lại.');
    }

    const noiDung = await phanHoi.json().catch(() => null);
    if (!phanHoi.ok) {
        const cacLoi = Object.values(noiDung?.errors || {}).flat();
        throw new Error(cacLoi[0] || noiDung?.title || 'Chưa thể xử lý yêu cầu. Vui lòng thử lại.');
    }

    return noiDung;
}
