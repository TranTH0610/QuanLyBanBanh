import {
    layThongTinCaNhan, capNhatThongTinCaNhan, luuDiaChiGiao
} from '../../ApiClients/KhachHang/UC03_ThongTinCaNhan/KhachThongTinCaNhan.js';
import { hienThiThongTinCaNhan, hienThiBieuMauDiaChi } from './GiaoDienThongTinCaNhan.js';
import { esc, formError, modal, closeModal, toast } from '../../DungChung/components.js';

let hoSoHienTai;
let yeuCauTai;
let yeuCauLuu;

/** Tải hồ sơ thật và bỏ phản hồi cũ nếu người dùng đã chuyển trang hoặc đăng xuất. */
export async function taiThongTinCaNhan() {
    huyXuLyThongTinCaNhan();
    const khung = document.querySelector('[data-noi-dung-ho-so]');
    if (!khung) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauTai = boHuy;
    const gioiHanCho = setTimeout(() => boHuy.abort('qua-han'), 10000);
    khung.setAttribute('aria-busy', 'true');
    khung.innerHTML = '<p class="panel" role="status">Đang tải thông tin cá nhân…</p>';

    try {
        const hoSo = await layThongTinCaNhan(boHuy.signal);
        if (khung.isConnected && !boHuy.signal.aborted) {
            hoSoHienTai = hoSo;
            khung.innerHTML = hienThiThongTinCaNhan(hoSo);
        }
    } catch (loi) {
        if (khung.isConnected && boHuy.signal.reason !== 'chuyen-trang') {
            const thongBao = boHuy.signal.aborted ? 'Tải hồ sơ quá lâu. Vui lòng thử lại.' : loi.message;
            khung.innerHTML = `<div class="panel"><p role="alert">${esc(thongBao)}</p>
                <button class="btn secondary" style="margin-top:16px" data-action="tai-lai-ho-so">Thử lại</button></div>`;
        }
    } finally {
        clearTimeout(gioiHanCho);
        khung.removeAttribute('aria-busy');
        if (yeuCauTai === boHuy) {
            yeuCauTai = null;
        }
    }
}

/** Mở hộp thêm/sửa từ danh sách địa chỉ của hồ sơ đã tải, không lấy dữ liệu mẫu. */
export function moBieuMauDiaChi(maDiaChi = null) {
    if (!hoSoHienTai) {
        throw new Error('Vui lòng tải lại hồ sơ trước khi sửa địa chỉ.');
    }

    const diaChi = maDiaChi
        ? hoSoHienTai.cacDiaChi.find(muc => muc.maDiaChi === Number(maDiaChi))
        : null;
    if (maDiaChi && !diaChi) {
        throw new Error('Không tìm thấy địa chỉ trong hồ sơ của bạn.');
    }

    if (diaChi) {
        const bieuMau = document.querySelector('[data-form="profile"]');
        bieuMau.elements.maDiaChiHoSo.value = String(diaChi.maDiaChi);
        dienDiaChiVaoHoSo(bieuMau, diaChi);
        bieuMau.elements.diaChiDayDuHoSo.focus();
        return;
    }

    modal(diaChi ? 'Chỉnh sửa địa chỉ' : 'Thêm địa chỉ giao hàng', hienThiBieuMauDiaChi(hoSoHienTai, diaChi));
}

/** Lưu liên hệ hoặc địa chỉ qua API; giữ nội dung nhập khi có lỗi và chặn gửi lặp. */
export async function luuThongTinCaNhan(bieuMau) {
    if (bieuMau.dataset.dangXuLy === 'true' || !bieuMau.reportValidity()) {
        return;
    }

    const laDiaChi = bieuMau.dataset.form === 'dia-chi-ca-nhan';
    const duLieu = Object.fromEntries(new FormData(bieuMau));
    if (laDiaChi) {
        duLieu.datLamMacDinh = bieuMau.elements.datLamMacDinh.checked;
    } else if (bieuMau.elements.maDiaChiHoSo) {
        duLieu.diaChi = {
            maDiaChi: Number(duLieu.maDiaChiHoSo),
            nguoiNhan: duLieu.nguoiNhanHoSo,
            soDienThoaiNhan: duLieu.soDienThoaiNhanHoSo,
            diaChiDayDu: duLieu.diaChiDayDuHoSo,
            datLamMacDinh: bieuMau.elements.datLamMacDinhHoSo.checked
        };
        delete duLieu.maDiaChiHoSo;
        delete duLieu.nguoiNhanHoSo;
        delete duLieu.soDienThoaiNhanHoSo;
        delete duLieu.diaChiDayDuHoSo;
        delete duLieu.datLamMacDinhHoSo;
    }

    if (yeuCauLuu) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauLuu = boHuy;
    const gioiHanCho = setTimeout(() => boHuy.abort('qua-han'), 10000);
    const nutGui = bieuMau.querySelector('button[type="submit"]');
    const trangThai = bieuMau.querySelector('[data-luu-ho-so-status]');
    bieuMau.querySelector('[data-form-error]')?.remove();
    bieuMau.dataset.dangXuLy = 'true';
    bieuMau.setAttribute('aria-busy', 'true');
    nutGui.disabled = true;
    trangThai.textContent = 'Đang lưu thông tin…';

    try {
        const hoSo = laDiaChi
            ? await luuDiaChiGiao(bieuMau.dataset.id, duLieu, boHuy.signal)
            : await capNhatThongTinCaNhan(duLieu, boHuy.signal);
        if (!bieuMau.isConnected || boHuy.signal.aborted) {
            return;
        }

        hoSoHienTai = hoSo;
        if (laDiaChi) {
            closeModal();
        }

        const khung = document.querySelector('[data-noi-dung-ho-so]');
        if (khung) {
            khung.innerHTML = hienThiThongTinCaNhan(hoSo);
        }

        toast('Đã lưu thông tin của bạn.');
    } catch (loi) {
        if (bieuMau.isConnected && boHuy.signal.reason !== 'chuyen-trang') {
            const loiHienThi = boHuy.signal.aborted
                ? new Error('Phản hồi chậm. Vui lòng tải lại hồ sơ để kiểm tra kết quả lưu.')
                : loi;
            formError(bieuMau, loiHienThi);
        }
    } finally {
        clearTimeout(gioiHanCho);
        bieuMau.dataset.dangXuLy = 'false';
        bieuMau.removeAttribute('aria-busy');
        nutGui.disabled = false;
        trangThai.textContent = '';
        if (yeuCauLuu === boHuy) {
            yeuCauLuu = null;
        }
    }
}

/** Hủy chờ khi rời trang và xóa hồ sơ trong bộ nhớ để không lẫn dữ liệu giữa hai tài khoản. */
export function huyXuLyThongTinCaNhan() {
    yeuCauTai?.abort('chuyen-trang');
    yeuCauLuu?.abort('chuyen-trang');
    yeuCauTai = null;
    yeuCauLuu = null;
    hoSoHienTai = null;
}

/** Điền địa chỉ được chọn vào form chung mà không làm mất liên hệ đang nhập. */
function dienDiaChiVaoHoSo(bieuMau, diaChi) {
    bieuMau.elements.nguoiNhanHoSo.value = diaChi.nguoiNhan;
    bieuMau.elements.soDienThoaiNhanHoSo.value = diaChi.soDienThoaiNhan;
    bieuMau.elements.diaChiDayDuHoSo.value = diaChi.diaChiDayDu;
    bieuMau.elements.datLamMacDinhHoSo.checked = diaChi.laMacDinh;
    bieuMau.elements.datLamMacDinhHoSo.disabled = diaChi.laMacDinh;
}

/** Chuyển địa chỉ đang sửa; chỉ nút lưu mới gửi yêu cầu ghi lên BackEnd. */
function xuLyChonDiaChi(suKien) {
    if (!suKien.target.matches('[data-form="profile"] [name="maDiaChiHoSo"]') || !hoSoHienTai) {
        return;
    }

    const diaChi = hoSoHienTai.cacDiaChi.find(muc => muc.maDiaChi === Number(suKien.target.value));
    if (diaChi) {
        dienDiaChiVaoHoSo(suKien.target.form, diaChi);
    }
}

document.addEventListener('change', xuLyChonDiaChi);
