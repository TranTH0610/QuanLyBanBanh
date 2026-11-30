import { guiJson } from '../../DungChung/KhachHttp.js';

/** Gửi thông tin UC-02 qua HTTP, không tự thêm quyền và không lưu mật khẩu. */
export async function guiDangKy(yeuCau, tinHieuHuy) {
    const phanHoi = await guiJson('/api/dang-ky', yeuCau, tinHieuHuy);

    const noiDung = await phanHoi.json().catch(() => null);
    if (phanHoi.status === 201 && noiDung?.maTaiKhoan > 0 && noiDung?.maKhachHang > 0) {
        return noiDung;
    }

    if (phanHoi.status === 400) {
        const cacLoi = Object.values(noiDung?.errors || {}).flat();
        throw new Error(cacLoi[0] || 'Vui lòng kiểm tra lại thông tin đăng ký.');
    }

    if (phanHoi.status === 409) {
        throw new Error(noiDung?.title || 'Tên đăng nhập, số điện thoại hoặc email đã được sử dụng.');
    }

    throw new Error('Chưa thể đăng ký. Vui lòng thử lại sau.');
}
