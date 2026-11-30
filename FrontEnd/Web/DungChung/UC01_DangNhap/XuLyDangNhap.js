import { guiDangNhap } from '../../ApiClients/DungChung/UC01_DangNhap/KhachDangNhap.js';
import { nhanPhienDangNhap, layDuongDanSauDangNhap } from './PhienDangNhap.js';
import { formError } from '../components.js';

let yeuCauDangXuLy;

/** Gửi một lần đăng nhập; giữ nội dung form khi lỗi và chặn việc nhấn gửi lặp. */
export async function xuLyDangNhap(bieuMau, duongDanQuayLai, chuyenTrang) {
    if (bieuMau.dataset.dangXuLy === 'true') {
        return;
    }

    const tenDangNhap = bieuMau.elements.username.value.trim();
    const matKhau = bieuMau.elements.password.value;

    if (!tenDangNhap || !matKhau) {
        formError(bieuMau, new Error('Vui lòng nhập tên đăng nhập và mật khẩu.'));
        return;
    }

    huyDangNhapDangXuLy();
    const boHuy = new AbortController();
    yeuCauDangXuLy = boHuy;
    const gioiHanCho = setTimeout(() => boHuy.abort('qua-han'), 10000);
    const nutDangNhap = bieuMau.querySelector('button[type="submit"]');
    const trangThai = bieuMau.querySelector('[data-dang-nhap-status]');

    bieuMau.querySelector('[data-form-error]')?.remove();
    bieuMau.dataset.dangXuLy = 'true';
    bieuMau.setAttribute('aria-busy', 'true');
    nutDangNhap.disabled = true;
    trangThai.textContent = 'Đang đăng nhập…';

    try {
        const phanHoi = await guiDangNhap(tenDangNhap, matKhau, boHuy.signal);

        // Bỏ kết quả cũ nếu người dùng đã chuyển khỏi form trong lúc chờ API.
        if (!bieuMau.isConnected || boHuy.signal.aborted) {
            return;
        }

        nhanPhienDangNhap(phanHoi);
        bieuMau.elements.password.value = '';
        chuyenTrang(layDuongDanSauDangNhap(duongDanQuayLai));
    } catch (loi) {
        if (bieuMau.isConnected && boHuy.signal.reason !== 'chuyen-trang') {
            const loiHienThi = boHuy.signal.aborted
                ? new Error('Máy chủ phản hồi chậm. Vui lòng thử lại.')
                : loi;
            formError(bieuMau, loiHienThi);
        }
    } finally {
        clearTimeout(gioiHanCho);
        bieuMau.dataset.dangXuLy = 'false';
        bieuMau.removeAttribute('aria-busy');
        nutDangNhap.disabled = false;
        trangThai.textContent = '';

        if (yeuCauDangXuLy === boHuy) {
            yeuCauDangXuLy = null;
        }
    }
}

/** Hủy yêu cầu cũ khi đổi trang để phản hồi đến muộn không mở nhầm phiên. */
export function huyDangNhapDangXuLy() {
    yeuCauDangXuLy?.abort('chuyen-trang');
    yeuCauDangXuLy = null;
}
