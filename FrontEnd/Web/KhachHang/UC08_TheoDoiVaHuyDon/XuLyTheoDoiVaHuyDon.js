import { layDanhSachDon, layChiTietDon, guiHuyDon } from '../../ApiClients/KhachHang/UC08_TheoDoiVaHuyDon/KhachTheoDoiVaHuyDon.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { esc, modal, closeModal, formError, toast } from '../../DungChung/components.js';
import { hienThiDanhSachDon, hienThiChiTietDon, hienThiXacNhanHuyDon } from './GiaoDienTheoDoiVaHuyDon.js';

let yeuCauTai;
let yeuCauHuy;
let donDangXem;

/** Tải danh sách hoặc chi tiết theo URL, chặn phản hồi cũ ghi vào trang/tài khoản mới. */
export async function taiTrangTheoDoiDon(thamSo = new URLSearchParams(location.hash.split('?')[1] || '')) {
    yeuCauTai?.abort('tai-moi');
    donDangXem = null;
    const khung = document.querySelector('[data-noi-dung-theo-doi-don]');
    const phien = layPhienDangNhap()?.maTruyCap;
    if (!khung || !phien) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauTai = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 12000);
    khung.innerHTML = '<p class="panel" role="status">Đang tải đơn hàng…</p>';
    khung.setAttribute('aria-busy', 'true');
    try {
        const maDon = thamSo.get('maDon');
        const ketQua = maDon ? await layChiTietDon(maDon, boHuy.signal) : await layDanhSachDon(boHuy.signal);
        if (conDungTrang(khung, boHuy, phien)) {
            if (maDon) {
                donDangXem = ketQua.donHang;
                khung.innerHTML = hienThiChiTietDon(ketQua);
            } else {
                khung.innerHTML = hienThiDanhSachDon(ketQua, thamSo.get('status') || 'all');
            }
        }
    } catch (loi) {
        if (conDungTrang(khung, boHuy, phien) || (yeuCauTai === boHuy && boHuy.signal.reason === 'qua-han'
            && khung.isConnected && layPhienDangNhap()?.maTruyCap === phien)) {
            khung.innerHTML = `<section class="panel"><p role="alert">${esc(boHuy.signal.aborted
                ? 'Tải đơn quá lâu. Vui lòng thử lại.' : loi.message)}</p><div class="modal-actions">
                <a class="btn secondary" href="#orders">Danh sách đơn</a>
                <button class="btn" data-action="tai-lai-don">Thử lại</button></div></section>`;
        }
    } finally {
        clearTimeout(henHuy);
        if (yeuCauTai === boHuy) {
            khung.removeAttribute('aria-busy');
            yeuCauTai = null;
        }
    }
}

/** Mở xác nhận trước khi gửi; nút quay lại không phát sinh yêu cầu hủy. */
export function hoiHuyDon() {
    if (donDangXem?.trangThaiDon === 'CHO_XAC_NHAN' && !yeuCauHuy) {
        modal('Hủy đơn bánh?', hienThiXacNhanHuyDon(donDangXem.maDon));
    }
}

/** Gửi một lần và tải lại dữ liệu máy chủ cả khi xung đột hoặc chưa biết kết quả do lỗi mạng. */
export async function xacNhanHuyDon(bieuMau) {
    if (yeuCauHuy || !donDangXem || !bieuMau.reportValidity()) {
        return;
    }

    const maDon = donDangXem.maDon;
    const phien = layPhienDangNhap()?.maTruyCap;
    const khung = document.querySelector('[data-noi-dung-theo-doi-don]');
    const boHuy = new AbortController();
    yeuCauHuy = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 12000);
    const nut = bieuMau.querySelector('button[type="submit"]');
    nut.disabled = true;
    bieuMau.setAttribute('aria-busy', 'true');
    try {
        await guiHuyDon(maDon, bieuMau.elements.lyDo.value, boHuy.signal);
        if (conDungTrang(khung, boHuy, phien)) {
            closeModal();
            toast('Đã hủy đơn và giải phóng lượng bánh đang giữ.');
            await taiTrangTheoDoiDon();
        }
    } catch (loi) {
        if (khung?.isConnected && layPhienDangNhap()?.maTruyCap === phien && yeuCauHuy === boHuy
            && (!boHuy.signal.aborted || boHuy.signal.reason === 'qua-han')) {
            if (loi.maHttp === 400) {
                formError(bieuMau, loi);
            } else {
                closeModal();
                await taiTrangTheoDoiDon();
                toast(loi.maHttp === 409 ? loi.message : 'Chưa xác định được kết quả hủy. Đã tải lại đơn để bạn kiểm tra.');
            }
        }
    } finally {
        clearTimeout(henHuy);
        nut.disabled = false;
        bieuMau.removeAttribute('aria-busy');
        if (yeuCauHuy === boHuy) {
            yeuCauHuy = null;
        }
    }
}

/** Hủy phản hồi của trang cũ khi đổi trang/phiên; tải lần sau luôn đọc lại trạng thái thật. */
export function huyXuLyTheoDoiDon() {
    yeuCauTai?.abort('chuyen-trang');
    yeuCauHuy?.abort('chuyen-trang');
    yeuCauTai = null;
    yeuCauHuy = null;
    donDangXem = null;
}

/** Kiểm tra cả phần tử, tín hiệu hủy và danh tính phiên trước khi đổi giao diện. */
function conDungTrang(khung, boHuy, phien) {
    return khung?.isConnected && !boHuy.signal.aborted && layPhienDangNhap()?.maTruyCap === phien;
}
