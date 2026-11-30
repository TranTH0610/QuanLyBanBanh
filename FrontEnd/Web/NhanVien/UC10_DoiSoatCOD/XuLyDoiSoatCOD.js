import { traCuuCOD, xemKhoanCOD } from '../../ApiClients/DungChung/UC10_1_TraCuuCOD/KhachTraCuuCOD.js';
import { banGiaoCOD } from '../../ApiClients/NhanVien/UC10_2_BanGiaoCOD/KhachBanGiaoCOD.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { modal, closeModal } from '../../DungChung/components.js';
import { hienThiDanhSachCOD, hienThiChiTietCOD } from './GiaoDienDoiSoatCOD.js';

let huyTrang;

/** Hủy các phản hồi cũ khi đổi trang hoặc đăng xuất. */
export function huyXuLyCOD() {
    huyTrang?.abort();
    huyTrang = null;
}

/** Định dạng ngày theo lịch địa phương, tránh lệch ngày khi chuyển UTC. */
function ngayDiaPhuong(ngay) {
    return [ngay.getFullYear(), String(ngay.getMonth() + 1).padStart(2, '0'), String(ngay.getDate()).padStart(2, '0')].join('-');
}

/** Gắn xử lý riêng cho màn hình UC-10; không thao tác kho dữ liệu mẫu. */
export function taiTrangCOD() {
    huyXuLyCOD();
    const dieuKhien = new AbortController();
    huyTrang = dieuKhien;
    const phien = layPhienDangNhap();
    const trang = document.querySelector('#trang-cod');
    const formLoc = trang.querySelector('#loc-cod');
    const thongBao = trang.querySelector('#thong-bao-cod');
    const danhSach = trang.querySelector('#danh-sach-cod');
    const denNgay = new Date();
    const tuNgay = new Date();
    tuNgay.setDate(tuNgay.getDate() - 30);
    formLoc.elements.tuNgay.value = ngayDiaPhuong(tuNgay);
    formLoc.elements.denNgay.value = ngayDiaPhuong(denNgay);
    let dangTai = false;

    /** Chỉ cho phép phản hồi tác động đúng trang và phiên đã khởi tạo. */
    function conHieuLuc() {
        return !dieuKhien.signal.aborted && trang.isConnected
            && layPhienDangNhap()?.maTruyCap === phien?.maTruyCap;
    }

    /** Tra cứu và hiển thị trạng thái trống/lỗi, không giữ bảng cũ sau khi lỗi. */
    async function taiDanhSach() {
        if (dangTai || !conHieuLuc()) return;
        const batDau = new Date(formLoc.elements.tuNgay.value + 'T00:00:00');
        const ketThuc = new Date(formLoc.elements.denNgay.value + 'T23:59:59.999');
        if (!Number.isFinite(batDau.getTime()) || !Number.isFinite(ketThuc.getTime()) || batDau > ketThuc) {
            thongBao.textContent = 'Khoảng ngày không hợp lệ.';
            return;
        }

        dangTai = true;
        formLoc.querySelector('button').disabled = true;
        thongBao.textContent = 'Đang tải khoản COD…';
        danhSach.innerHTML = '';
        try {
            const cacKhoan = await traCuuCOD({ TuNgay: batDau.toISOString(), DenNgay: ketThuc.toISOString(),
                TuKhoa: formLoc.elements.tuKhoa.value.trim(), TrangThai: formLoc.elements.trangThai.value }, dieuKhien.signal);
            if (!conHieuLuc()) return;
            thongBao.textContent = cacKhoan.length ? `${cacKhoan.length} khoản COD` : 'Không có khoản COD phù hợp.';
            danhSach.innerHTML = hienThiDanhSachCOD(cacKhoan);
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message + ' Bấm Tra cứu để thử lại.';
        } finally {
            dangTai = false;
            if (conHieuLuc()) formLoc.querySelector('button').disabled = false;
        }
    }

    formLoc.addEventListener('submit', suKien => {
        suKien.preventDefault();
        taiDanhSach();
    }, { signal: dieuKhien.signal });

    danhSach.addEventListener('click', async suKien => {
        const nut = suKien.target.closest('[data-khoan-cod]');
        if (!nut || nut.disabled) return;
        nut.disabled = true;
        try {
            const khoan = await xemKhoanCOD(Number(nut.dataset.khoanCod), dieuKhien.signal);
            if (!conHieuLuc()) return;
            modal('Bàn giao COD', hienThiChiTietCOD(khoan));
            const formNhan = document.querySelector('#nhan-tien-cod');
            if (!formNhan) return;
            let dangLuu = false;
            formNhan.addEventListener('submit', async suKienLuu => {
                suKienLuu.preventDefault();
                if (dangLuu || !conHieuLuc()) return;
                dangLuu = true;
                const nutLuu = formNhan.querySelector('[type="submit"]');
                nutLuu.disabled = true;
                const loiForm = formNhan.querySelector('#loi-nhan-tien-cod');
                try {
                    await banGiaoCOD(khoan.maPhieuThu, {
                        SoTienBanGiao: Number(formNhan.elements.soTien.value),
                        DaNhanTien: formNhan.elements.daNhanTien.checked
                    }, dieuKhien.signal);
                    if (!conHieuLuc()) return;
                    if (formNhan.isConnected) closeModal();
                    await taiDanhSach();
                } catch (loi) {
                    if (!conHieuLuc() || !formNhan.isConnected) return;
                    loiForm.textContent = loi.message;
                    if (loi.maHttp === 400) {
                        nutLuu.disabled = false;
                        dangLuu = false;
                    } else {
                        // Không tự gửi lại khi chưa biết giao dịch đã ghi hay chưa.
                        loiForm.textContent += ' Đóng hộp thoại và Tra cứu lại trước khi tiếp tục.';
                        await taiDanhSach();
                    }
                }
            }, { signal: dieuKhien.signal });
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message;
        } finally {
            if (nut.isConnected) nut.disabled = false;
        }
    }, { signal: dieuKhien.signal });
    taiDanhSach();
}
