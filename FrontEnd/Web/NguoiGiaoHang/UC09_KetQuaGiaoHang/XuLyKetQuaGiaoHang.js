import { layCacLanGiao, layLanGiao, guiGiaoThanhCong, guiGiaoThatBai } from '../../ApiClients/NguoiGiaoHang/UC09_KetQuaGiaoHang/KhachKetQuaGiaoHang.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { esc, modal, closeModal, toast, formError } from '../../DungChung/components.js';
import {
    hienThiDanhSachGiaoHang, hienThiChiTietGiaoHang, hienThiXacNhanThanhCong, hienThiXacNhanThatBai
} from './GiaoDienKetQuaGiaoHang.js';

let yeuCauTai;
let yeuCauChiTiet;
let yeuCauGhi;

/** Tải phân công thật theo JWT; lỗi không thay bằng danh sách mẫu. */
export async function taiTrangGiaoHang() {
    yeuCauTai?.abort('tai-moi');
    const khung = document.querySelector('[data-noi-dung-giao-hang]');
    const phien = layPhienDangNhap()?.maTruyCap;
    if (!khung || !phien) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauTai = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 12000);
    khung.innerHTML = '<p class="panel" role="status">Đang tải phân công…</p>';
    khung.setAttribute('aria-busy', 'true');
    try {
        const cacLan = await layCacLanGiao(boHuy.signal);
        if (conDungTrang(khung, boHuy, phien)) {
            const thamSo = new URLSearchParams(location.hash.split('?')[1] || '');
            const boLoc = { HOAN_THANH: 'THANH_CONG', GIAO_THAT_BAI: 'THAT_BAI' }[thamSo.get('status')]
                || thamSo.get('status') || 'DANG_GIAO';
            khung.innerHTML = hienThiDanhSachGiaoHang(cacLan, boLoc);
        }
    } catch (loi) {
        if (khung.isConnected && layPhienDangNhap()?.maTruyCap === phien && yeuCauTai === boHuy
            && (!boHuy.signal.aborted || boHuy.signal.reason === 'qua-han')) {
            khung.innerHTML = `<section class="panel"><p role="alert">${esc(boHuy.signal.aborted
                ? 'Tải phân công quá lâu. Vui lòng thử lại.' : loi.message)}</p>
                <button class="btn" data-action="tai-lai-giao-hang">Thử lại</button></section>`;
        }
    } finally {
        clearTimeout(henHuy);
        if (yeuCauTai === boHuy) {
            khung.removeAttribute('aria-busy');
            yeuCauTai = null;
        }
    }
}

/** Tải chi tiết mới trước khi mở hộp xem/xác nhận, không tin bản ghi đã có trên DOM. */
export async function moThaoTacGiaoHang(maLan, thaoTac) {
    if (yeuCauGhi || !Number.isInteger(Number(maLan)) || Number(maLan) <= 0) {
        return;
    }

    yeuCauChiTiet?.abort('mo-moi');
    const khung = document.querySelector('[data-noi-dung-giao-hang]');
    const phien = layPhienDangNhap()?.maTruyCap;
    const boHuy = new AbortController();
    yeuCauChiTiet = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 12000);
    try {
        const lan = await layLanGiao(maLan, boHuy.signal);
        if (!conDungTrang(khung, boHuy, phien)) {
            return;
        }

        if (thaoTac === 'xem-lan-giao') {
            modal('Chi tiết lần giao', hienThiChiTietGiaoHang(lan));
        } else if (!lan.choPhepCapNhat) {
            toast('Lần giao đã được xử lý. Đã tải lại phân công.');
            await taiTrangGiaoHang();
        } else if (thaoTac === 'bao-giao-thanh-cong') {
            modal('Xác nhận giao thành công', hienThiXacNhanThanhCong(lan));
        } else {
            modal('Ghi nhận giao thất bại', hienThiXacNhanThatBai(lan));
        }
    } catch (loi) {
        if (khung?.isConnected && layPhienDangNhap()?.maTruyCap === phien && yeuCauChiTiet === boHuy
            && (!boHuy.signal.aborted || boHuy.signal.reason === 'qua-han')) {
            toast(boHuy.signal.aborted ? 'Tải chi tiết quá lâu. Vui lòng thử lại.' : loi.message);
        }
    } finally {
        clearTimeout(henHuy);
        if (yeuCauChiTiet === boHuy) {
            yeuCauChiTiet = null;
        }
    }
}

/** Chỉ gửi khi xác nhận; lỗi đầu vào giữ form, lỗi mạng/xung đột tải lại để biết kết quả thật. */
export async function luuKetQuaGiaoHang(bieuMau) {
    if (yeuCauGhi || !bieuMau.reportValidity()) {
        return;
    }

    const maLan = bieuMau.dataset.id;
    const thanhCong = bieuMau.dataset.form === 'giao-thanh-cong-that';
    const phien = layPhienDangNhap()?.maTruyCap;
    const khung = document.querySelector('[data-noi-dung-giao-hang]');
    const boHuy = new AbortController();
    yeuCauGhi = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 15000);
    const nut = bieuMau.querySelector('button[type="submit"]');
    nut.disabled = true;
    bieuMau.setAttribute('aria-busy', 'true');
    bieuMau.querySelector('[data-form-error]')?.remove();
    try {
        if (thanhCong) {
            await guiGiaoThanhCong(maLan, {
                soTienThu: Number(bieuMau.elements.soTienThu.value),
                daGiaoVaThuTien: bieuMau.elements.daGiaoVaThuTien.checked
            }, boHuy.signal);
        } else {
            await guiGiaoThatBai(maLan, bieuMau.elements.lyDo.value, boHuy.signal);
        }

        if (conDungTrang(khung, boHuy, phien)) {
            closeModal();
            await taiTrangGiaoHang();
            toast(thanhCong ? 'Đã ghi nhận giao thành công và thu đủ COD.' : 'Đã ghi nhận giao thất bại. Cửa hàng sẽ xử lý tiếp.');
        }
    } catch (loi) {
        if (khung?.isConnected && layPhienDangNhap()?.maTruyCap === phien && yeuCauGhi === boHuy
            && (!boHuy.signal.aborted || boHuy.signal.reason === 'qua-han')) {
            if (loi.maHttp === 400) {
                formError(bieuMau, loi);
            } else {
                closeModal();
                await taiTrangGiaoHang();
                toast(loi.maHttp === 409 || loi.maHttp === 404 ? loi.message
                    : 'Chưa xác định được kết quả. Đã tải lại phân công; hãy kiểm tra trước khi thử tiếp.');
            }
        }
    } finally {
        clearTimeout(henHuy);
        nut.disabled = false;
        bieuMau.removeAttribute('aria-busy');
        if (yeuCauGhi === boHuy) {
            yeuCauGhi = null;
        }
    }
}

/** Hủy phản hồi trang cũ, không để tài khoản/trang mới nhận dữ liệu cũ. */
export function huyXuLyGiaoHang() {
    yeuCauTai?.abort('chuyen-trang');
    yeuCauChiTiet?.abort('chuyen-trang');
    yeuCauGhi?.abort('chuyen-trang');
    yeuCauTai = null;
    yeuCauChiTiet = null;
    yeuCauGhi = null;
}

/** Đối chiếu phần tử, phiên và tín hiệu hủy trước khi cập nhật giao diện. */
function conDungTrang(khung, boHuy, phien) {
    return khung?.isConnected && !boHuy.signal.aborted && layPhienDangNhap()?.maTruyCap === phien;
}
