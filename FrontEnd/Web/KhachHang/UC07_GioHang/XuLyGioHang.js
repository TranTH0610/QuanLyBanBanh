import { layGioHang, themBanhVaoGio, doiSoLuongTrongGio, xoaBanhKhoiGio }
    from '../../ApiClients/KhachHang/UC07_GioHang/KhachGioHang.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { esc, modal, closeModal, toast, formError } from '../../DungChung/components.js';
import { ganXuLyAnhBanh } from '../../DungChung/HienThiAnhBanh.js';
import { hienThiGioHang } from './GiaoDienGioHang.js';

let maPhienDem = null;
let soLuongDaDem = 0;
let yeuCauDem;
let yeuCauTrang;
let yeuCauGhi;

/** Chỉ trả số lượng đã đọc từ API của đúng phiên hiện tại. */
export function laySoLuongGio() {
    return maPhienDem === layPhienDangNhap()?.maTruyCap ? soLuongDaDem : 0;
}

/** Xóa bộ đếm và hủy phản hồi đang chờ khi đăng xuất hoặc hết phiên. */
export function xoaBoNhoGio() {
    huyXuLyGioHang();
    yeuCauDem?.abort();
    yeuCauDem = null;
    maPhienDem = null;
    soLuongDaDem = 0;
}

/** Đọc lại giỏ sau đặt đơn để bộ đếm không giữ số lượng cũ hoặc lẫn tài khoản. */
export function lamMoiGioSauDat() {
    xoaBoNhoGio();
    window.dispatchEvent(new Event('lvs:gio-hang-cap-nhat'));
    void dongBoSoLuongGio();
}

/** Hủy xử lý gắn với trang cũ; yêu cầu ghi có thể đã commit nên lần xem sau luôn đọc lại API. */
export function huyXuLyGioHang() {
    yeuCauTrang?.abort();
    if (yeuCauGhi && !yeuCauGhi.signal.aborted) {
        maPhienDem = null;
    }
    yeuCauGhi?.abort();
}

/** Nạp bộ đếm một lần mỗi phiên, không đọc giỏ mẫu hoặc localStorage. */
export async function dongBoSoLuongGio() {
    const phien = layPhienDangNhap();
    if (phien?.vaiTro !== 'KHACH_HANG' || maPhienDem === phien.maTruyCap || yeuCauDem) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauDem = boHuy;
    const henHuy = setTimeout(() => boHuy.abort(), 10000);
    try {
        const gio = await layGioHang(boHuy.signal);
        nhanSoLuong(gio, phien.maTruyCap, boHuy);
    } catch {
        // Bộ đếm phụ không che nội dung trang; trang giỏ vẫn có lỗi/thử lại đầy đủ.
    } finally {
        clearTimeout(henHuy);
        if (yeuCauDem === boHuy) {
            yeuCauDem = null;
        }
    }
}

/** Tải giỏ của khách hiện tại và giữ riêng trạng thái trống/lỗi/tải. */
export async function taiGioHang() {
    const phien = layPhienDangNhap();
    const khung = document.querySelector('[data-noi-dung-gio]');
    if (phien?.vaiTro !== 'KHACH_HANG' || !khung) {
        return;
    }

    yeuCauTrang?.abort();
    const boHuy = new AbortController();
    yeuCauTrang = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 10000);
    khung.setAttribute('aria-busy', 'true');
    try {
        const gio = await layGioHang(boHuy.signal);
        if (nhanSoLuong(gio, phien.maTruyCap, boHuy) && khung.isConnected) {
            veGio(khung, gio);
        }
    } catch (loi) {
        if (khung.isConnected && (boHuy.signal.reason === 'qua-han' || !boHuy.signal.aborted)) {
            khung.innerHTML = `<div class="panel" role="alert"><p>${esc(
                boHuy.signal.aborted ? 'Tải giỏ quá lâu. Vui lòng thử lại.' : loi.message)}</p>
                <button class="btn secondary" data-action="tai-lai-gio">Thử lại</button></div>`;
        }
    } finally {
        clearTimeout(henHuy);
        khung.removeAttribute('aria-busy');
    }
}

/** Thêm từ thẻ hoặc form chi tiết; khách chưa đăng nhập quay về giỏ sau đăng nhập. */
export async function themBanhThat(phanTu, soLuong = 1) {
    if (layPhienDangNhap()?.vaiTro !== 'KHACH_HANG') {
        location.hash = 'login?next=cart';
        toast('Vui lòng đăng nhập bằng tài khoản khách hàng để thêm bánh.');
        return;
    }

    await ghiGio(phanTu, tinHieu => themBanhVaoGio(Number(phanTu.dataset.id), soLuong, tinHieu),
        'Đã thêm bánh vào giỏ.');
}

/** Lưu số lượng nguyên dương, để BackEnd kiểm tra tồn hiện tại và quyền sở hữu. */
export async function luuSoLuongGio(bieuMau) {
    const soLuong = Number(new FormData(bieuMau).get('soLuong'));
    if (!Number.isInteger(soLuong) || soLuong < 1) {
        formError(bieuMau, new Error('Số lượng phải là số nguyên dương.'));
        return;
    }

    await ghiGio(bieuMau, tinHieu => doiSoLuongTrongGio(Number(bieuMau.dataset.id), soLuong, tinHieu),
        'Đã cập nhật số lượng.');
}

/** Chỉ gửi lệnh xóa sau khi người dùng xác nhận; Quay lại/Escape không ghi dữ liệu. */
export function hoiXoaBanh(maBanh) {
    modal('Xóa bánh khỏi giỏ?', `<p>Bạn muốn bỏ chiếc bánh này khỏi giỏ?</p>
        <div class="modal-actions"><button class="btn secondary" data-action="close-modal">Quay lại</button>
        <button class="btn" data-action="xac-nhan-xoa-banh-that" data-id="${Number(maBanh)}">Xóa bánh</button></div>`);
}

/** Xóa mục đã xác nhận và vẽ lại bằng kết quả thật từ API. */
export async function xacNhanXoaBanh(nut) {
    await ghiGio(nut, tinHieu => xoaBanhKhoiGio(Number(nut.dataset.id), tinHieu), 'Đã xóa bánh khỏi giỏ.');
}

/** Tuần tự hóa thao tác trên Web, chặn phản hồi phiên cũ và giữ form khi có lỗi. */
async function ghiGio(phanTu, thaoTac, thongBao) {
    if (yeuCauGhi && !yeuCauGhi.signal.aborted) {
        return;
    }

    const maTruyCap = layPhienDangNhap()?.maTruyCap;
    const boHuy = new AbortController();
    yeuCauGhi = boHuy;
    // Hủy lượt đọc cũ để nó không ghi đè bộ đếm sau khi thao tác đã hoàn thành.
    yeuCauDem?.abort();
    yeuCauTrang?.abort();
    const cacNut = phanTu.matches('form') ? [...phanTu.querySelectorAll('button')] : [phanTu];
    cacNut.forEach(nut => { nut.disabled = true; });
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 15000);
    try {
        const gio = await thaoTac(boHuy.signal);
        if (!nhanSoLuong(gio, maTruyCap, boHuy)) {
            return;
        }

        const khung = document.querySelector('[data-noi-dung-gio]');
        if (khung) {
            veGio(khung, gio);
        }

        closeModal();
        toast(thongBao);
    } catch (loi) {
        if (!phanTu.isConnected || (boHuy.signal.aborted && boHuy.signal.reason !== 'qua-han')) {
            return;
        }

        const thongBaoLoi = boHuy.signal.aborted
            ? 'Chưa xác định được kết quả lưu. Vui lòng tải lại giỏ trước khi thử tiếp.' : loi.message;
        if (phanTu.matches('form')) {
            formError(phanTu, new Error(thongBaoLoi));
        } else {
            toast(thongBaoLoi);
        }
    } finally {
        clearTimeout(henHuy);
        cacNut.forEach(nut => { nut.disabled = false; });
        if (yeuCauGhi === boHuy) {
            yeuCauGhi = null;
        }
    }
}

/** Chỉ nhận bộ đếm của phiên đã gửi yêu cầu; không để lộ giỏ giữa hai tài khoản. */
function nhanSoLuong(gio, maTruyCap, boHuy) {
    if (boHuy.signal.aborted || layPhienDangNhap()?.maTruyCap !== maTruyCap) {
        return false;
    }

    maPhienDem = maTruyCap;
    soLuongDaDem = gio.tongSoLuong;
    window.dispatchEvent(new Event('lvs:gio-hang-cap-nhat'));
    return true;
}

/** Dựng mục và gắn xử lý ảnh hỏng dùng chung với UC-04. */
function veGio(khung, gio) {
    khung.innerHTML = hienThiGioHang(gio);
    ganXuLyAnhBanh(khung);
}
