import { guiJson } from '../KhachHttp.js';

/** Gửi đúng hai trường UC-01; không gửi vai trò và không lưu mật khẩu. */
export async function guiDangNhap(tenDangNhap, matKhau, tinHieuHuy) {
    const phanHoi = await guiJson('/api/dang-nhap', { tenDangNhap, matKhau }, tinHieuHuy);

    if (!phanHoi.ok) {
        const thongBao = {
            400: 'Vui lòng kiểm tra tên đăng nhập và mật khẩu.',
            401: 'Tên đăng nhập hoặc mật khẩu không đúng.',
            403: 'Tài khoản đã bị khóa hoặc ngừng hoạt động.',
            503: 'Chưa thể đăng nhập. Vui lòng thử lại sau.'
        };

        throw new Error(thongBao[phanHoi.status] || 'Không thể đăng nhập. Vui lòng thử lại.');
    }

    try {
        return await phanHoi.json();
    } catch {
        throw new Error('Phản hồi đăng nhập không hợp lệ. Vui lòng thử lại.');
    }
}
