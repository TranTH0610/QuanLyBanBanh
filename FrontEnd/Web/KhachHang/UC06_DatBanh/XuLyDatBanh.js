import { xemTruocDatBanh, guiDatBanh, layKetQuaDatBanh } from '../../ApiClients/KhachHang/UC06_DatBanh/KhachDatBanh.js';
import { layThongTinCaNhan } from '../../ApiClients/KhachHang/UC03_ThongTinCaNhan/KhachThongTinCaNhan.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { esc, formError } from '../../DungChung/components.js';
import { lamMoiGioSauDat } from '../UC07_GioHang/XuLyGioHang.js';
import { hienThiFormDatBanh, hienThiTomTatDatBanh, hienThiDatBanhThanhCong } from './GiaoDienDatBanh.js';

let lanXemTruoc;
let hoSoDaTai;
let yeuCauTai;
let yeuCauDat;

/** Tải giỏ/giá và hồ sơ thật, hoặc xác nhận đơn đã đặt nếu URL có mã đơn. */
export async function taiTrangDatBanh(maDon = '') {
    huyXuLyDatBanh();
    const khung = document.querySelector('[data-noi-dung-dat-banh]');
    const maPhien = layPhienDangNhap()?.maTruyCap;
    if (!khung || !maPhien) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauTai = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 12000);
    khung.setAttribute('aria-busy', 'true');
    try {
        if (maDon) {
            const don = await layKetQuaDatBanh(maDon, boHuy.signal);
            if (conHieuLuc(khung, boHuy, maPhien)) {
                khung.innerHTML = hienThiDatBanhThanhCong(don);
                lamMoiGioSauDat();
            }
            return;
        }

        const [xemTruoc, hoSo] = await Promise.all([
            xemTruocDatBanh(boHuy.signal), layThongTinCaNhan(boHuy.signal)
        ]);
        if (conHieuLuc(khung, boHuy, maPhien)) {
            lanXemTruoc = xemTruoc;
            hoSoDaTai = hoSo;
            khung.innerHTML = hienThiFormDatBanh(xemTruoc, hoSo);
        }
    } catch (loi) {
        if (conHieuLuc(khung, boHuy, maPhien) || (khung.isConnected && boHuy.signal.reason === 'qua-han')) {
            khung.innerHTML = `<section class="panel"><p role="alert">${esc(
                boHuy.signal.aborted ? 'Tải thông tin quá lâu. Vui lòng thử lại.' : loi.message)}</p>
                <div class="modal-actions"><a class="btn secondary" href="#cart">Kiểm tra giỏ bánh</a>
                <button class="btn" data-action="tai-lai-dat-banh">Thử lại</button></div></section>`;
        }
    } finally {
        clearTimeout(henHuy);
        khung.removeAttribute('aria-busy');
        if (yeuCauTai === boHuy) {
            yeuCauTai = null;
        }
    }
}

/** Gửi một lần; lỗi mạng giữ nguyên mã xác nhận để thử lại không tạo hai đơn. */
export async function xacNhanDatBanh(bieuMau) {
    if (yeuCauDat || !lanXemTruoc || !bieuMau.reportValidity()) {
        return;
    }

    const maPhien = layPhienDangNhap()?.maTruyCap;
    const boHuy = new AbortController();
    yeuCauDat = boHuy;
    const henHuy = setTimeout(() => boHuy.abort('qua-han'), 15000);
    const nut = bieuMau.querySelector('button[type="submit"]');
    const trangThai = bieuMau.querySelector('[data-trang-thai-dat-banh]');
    const duLieu = Object.fromEntries(new FormData(bieuMau));
    duLieu.maXacNhan = lanXemTruoc.maXacNhan;
    bieuMau.querySelector('[data-form-error]')?.remove();
    nut.disabled = true;
    bieuMau.setAttribute('aria-busy', 'true');
    trangThai.textContent = 'Đang xác nhận và giữ bánh…';
    try {
        const don = await guiDatBanh(duLieu, boHuy.signal);
        if (conHieuLuc(bieuMau, boHuy, maPhien)) {
            lamMoiGioSauDat();
            location.hash = 'checkout?maDon=' + encodeURIComponent(don.maDon);
        }
    } catch (loi) {
        if (!bieuMau.isConnected || (boHuy.signal.aborted && boHuy.signal.reason !== 'qua-han')) {
            return;
        }

        trangThai.textContent = '';
        formError(bieuMau, new Error(boHuy.signal.aborted
            ? 'Phản hồi chậm. Giữ nguyên thông tin và thử lại để nhận đúng kết quả đơn.' : loi.message));
        if (loi.maHttp === 409) {
            // Không tự đặt lại. Cập nhật giá để khách xem và chủ động xác nhận lần nữa.
            try {
                const moi = await xemTruocDatBanh(boHuy.signal);
                if (conHieuLuc(bieuMau, boHuy, maPhien)) {
                    lanXemTruoc = moi;
                    bieuMau.querySelector('[data-tom-tat-dat-banh]').innerHTML = hienThiTomTatDatBanh(moi);
                    trangThai.textContent = 'Đã cập nhật giá/giỏ mới. Vui lòng kiểm tra rồi xác nhận lại.';
                }
            } catch {
                lanXemTruoc = null;
                trangThai.textContent = 'Giỏ cần được kiểm tra lại trước khi đặt.';
            }
        }
    } finally {
        clearTimeout(henHuy);
        nut.disabled = !lanXemTruoc;
        bieuMau.removeAttribute('aria-busy');
        if (yeuCauDat === boHuy) {
            yeuCauDat = null;
        }
    }
}

/** Hủy phản hồi trang cũ; nếu đang đặt phải đọc lại bộ đếm vì máy chủ có thể đã commit. */
export function huyXuLyDatBanh() {
    yeuCauTai?.abort('chuyen-trang');
    if (yeuCauDat) {
        yeuCauDat.abort('chuyen-trang');
        lamMoiGioSauDat();
    }
    yeuCauTai = null;
    yeuCauDat = null;
    lanXemTruoc = null;
    hoSoDaTai = null;
}

/** Không để phản hồi của tài khoản/trang cũ thay giao diện hiện tại. */
function conHieuLuc(phanTu, boHuy, maPhien) {
    return phanTu.isConnected && !boHuy.signal.aborted && layPhienDangNhap()?.maTruyCap === maPhien;
}

/** Chọn địa chỉ của chính hồ sơ đã tải; địa chỉ nhập khác chỉ dùng làm snapshot đơn. */
function chonDiaChi(suKien) {
    if (!suKien.target.matches('[data-chon-dia-chi-dat]') || !hoSoDaTai) {
        return;
    }
    const diaChi = hoSoDaTai.cacDiaChi.find(muc => muc.maDiaChi === Number(suKien.target.value));
    const bieuMau = suKien.target.form;
    bieuMau.elements.nguoiNhan.value = diaChi?.nguoiNhan || hoSoDaTai.hoTen;
    bieuMau.elements.soDienThoaiNhan.value = diaChi?.soDienThoaiNhan || hoSoDaTai.soDienThoai;
    bieuMau.elements.diaChiDayDu.value = diaChi?.diaChiDayDu || '';
}

document.addEventListener('change', chonDiaChi);
