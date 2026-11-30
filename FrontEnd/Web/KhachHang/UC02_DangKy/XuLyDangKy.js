import { guiDangKy } from '../../ApiClients/KhachHang/UC02_DangKy/KhachDangKy.js';
import { formError, toast } from '../../DungChung/components.js';

let yeuCauDangXuLy;

/** Đăng ký qua API một lần, giữ dữ liệu khi lỗi và trở về đăng nhập khi tạo thành công. */
export async function xuLyDangKy(bieuMau, chuyenTrang) {
    if (bieuMau.dataset.dangXuLy === 'true' || !bieuMau.reportValidity()) {
        return;
    }

    const duLieu = Object.fromEntries(new FormData(bieuMau));
    if (!duLieu.hoTen.trim() || !duLieu.tenDangNhap.trim()) {
        formError(bieuMau, new Error('Vui lòng nhập họ tên và tên đăng nhập.'));
        return;
    }

    if (duLieu.matKhau.length < 8 || duLieu.matKhau.trim().length === 0) {
        formError(bieuMau, new Error('Mật khẩu cần ít nhất 8 ký tự và không được chỉ gồm khoảng trắng.'));
        return;
    }

    if (duLieu.xacNhanMatKhau !== duLieu.matKhau) {
        formError(bieuMau, new Error('Mật khẩu xác nhận không khớp.'));
        return;
    }

    huyDangKyDangXuLy();
    const boHuy = new AbortController();
    yeuCauDangXuLy = boHuy;
    const gioiHanCho = setTimeout(() => boHuy.abort('qua-han'), 10000);
    const nutGui = bieuMau.querySelector('button[type="submit"]');
    const trangThai = bieuMau.querySelector('[data-dang-ky-status]');
    bieuMau.querySelector('[data-form-error]')?.remove();
    bieuMau.dataset.dangXuLy = 'true';
    bieuMau.setAttribute('aria-busy', 'true');
    nutGui.disabled = true;
    trangThai.textContent = 'Đang tạo tài khoản…';

    try {
        await guiDangKy(duLieu, boHuy.signal);
        if (!bieuMau.isConnected || boHuy.signal.aborted) {
            return;
        }

        bieuMau.elements.matKhau.value = '';
        bieuMau.elements.xacNhanMatKhau.value = '';
        chuyenTrang('login');
        toast('Đăng ký thành công. Bạn có thể đăng nhập bằng tài khoản vừa tạo.');
    } catch (loi) {
        if (bieuMau.isConnected && boHuy.signal.reason !== 'chuyen-trang') {
            const loiHienThi = boHuy.signal.aborted
                ? new Error('Phản hồi chậm. Hãy thử đăng nhập trước khi gửi đăng ký lại.')
                : loi;
            formError(bieuMau, loiHienThi);
        }
    } finally {
        clearTimeout(gioiHanCho);
        bieuMau.dataset.dangXuLy = 'false';
        bieuMau.removeAttribute('aria-busy');
        nutGui.disabled = false;
        trangThai.textContent = '';
        if (yeuCauDangXuLy === boHuy) {
            yeuCauDangXuLy = null;
        }
    }
}

/** Hủy chờ phản hồi khi đổi trang; không coi đây là lệnh xóa tài khoản đã tạo ở máy chủ. */
export function huyDangKyDangXuLy() {
    yeuCauDangXuLy?.abort('chuyen-trang');
    yeuCauDangXuLy = null;
}
