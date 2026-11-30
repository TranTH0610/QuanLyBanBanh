import { docKhachHang } from '../../ApiClients/NhanVien/UC14_QuanLyKhachHang/KhachTraCuuKhachHang.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { modal } from '../../DungChung/components.js';
import { hienThiDanhSachKhach, hienThiHoSoKhach } from './GiaoDienTraCuuKhachHang.js';

let huyTrang;

/** Bỏ phản hồi đang chờ khi chuyển trang hoặc đăng xuất. */
export function huyTraCuuKhachHang() {
    huyTrang?.abort();
    huyTrang = null;
}

/** Nối tìm kiếm và hồ sơ với API thật; không có thao tác khóa/mở trên Web nhân viên. */
export function taiTrangKhachHang() {
    huyTraCuuKhachHang();
    const huy = new AbortController();
    huyTrang = huy;
    const phien = layPhienDangNhap();
    const trang = document.querySelector('#trang-khach-hang-14');
    const form = trang.querySelector('#tim-khach-hang-14');
    const thongBao = trang.querySelector('#thong-bao-khach-14');
    const danhSach = trang.querySelector('#danh-sach-khach-14');
    let dangTai = false;
    let dangMo = false;

    /** Chỉ cập nhật trang và phiên đã phát sinh yêu cầu. */
    function conHieuLuc() {
        return !huy.signal.aborted && trang.isConnected && layPhienDangNhap()?.maTruyCap === phien?.maTruyCap;
    }

    /** Xóa bảng cũ khi tải để không nhầm kết quả nếu API lỗi. */
    async function timKhach() {
        if (dangTai || !conHieuLuc()) return;
        dangTai = true;
        form.querySelector('button').disabled = true;
        danhSach.innerHTML = '';
        thongBao.textContent = 'Đang tải khách hàng…';
        try {
            const cacKhach = await docKhachHang('?' + new URLSearchParams({ tuKhoa: form.elements.tuKhoa.value.trim() }), huy.signal);
            if (!conHieuLuc()) return;
            thongBao.textContent = cacKhach.length ? `${cacKhach.length} khách hàng phù hợp` : 'Không tìm thấy khách hàng phù hợp.';
            danhSach.innerHTML = hienThiDanhSachKhach(cacKhach);
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message + ' Bấm Tìm khách để thử lại.';
        } finally {
            dangTai = false;
            if (conHieuLuc()) form.querySelector('button').disabled = false;
        }
    }

    form.addEventListener('submit', suKien => {
        suKien.preventDefault();
        timKhach();
    }, { signal: huy.signal });

    danhSach.addEventListener('click', async suKien => {
        const nut = suKien.target.closest('[data-khach-14]');
        if (!nut || dangMo) return;
        dangMo = true;
        nut.disabled = true;
        try {
            const hoSo = await docKhachHang('/' + nut.getAttribute('data-khach-14'), huy.signal);
            if (conHieuLuc()) modal('Hồ sơ khách hàng', hienThiHoSoKhach(hoSo));
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message;
        } finally {
            dangMo = false;
            if (nut.isConnected) nut.disabled = false;
        }
    }, { signal: huy.signal });
    timKhach();
}
