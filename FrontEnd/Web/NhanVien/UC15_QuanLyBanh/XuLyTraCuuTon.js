import { traCuuTon } from '../../ApiClients/NhanVien/UC15_QuanLyBanh/KhachTraCuuTon.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { esc } from '../../DungChung/components.js';
import { hienThiTon } from './GiaoDienTraCuuTon.js';

let huyTrang;

/** Hủy yêu cầu khi rời trang hoặc đổi phiên. */
export function huyTraCuuTon() {
    huyTrang?.abort();
    huyTrang = null;
}

/** Tải tồn thật; xóa kết quả cũ khi lỗi và giữ bộ lọc để thử lại. */
export function taiTrangTon() {
    huyTraCuuTon();
    const huy = new AbortController();
    huyTrang = huy;
    const phien = layPhienDangNhap();
    const trang = document.querySelector('#trang-ton-15');
    const form = trang.querySelector('#tra-cuu-ton-15');
    const thongBao = trang.querySelector('#thong-bao-ton-15');
    const danhSach = trang.querySelector('#danh-sach-ton-15');
    let dangTai = false;

    /** Chỉ nhận phản hồi của đúng trang và phiên đã gửi. */
    function conHieuLuc() {
        return !huy.signal.aborted && trang.isConnected && layPhienDangNhap()?.maTruyCap === phien?.maTruyCap;
    }

    /** Kiểm tra bộ lọc, gọi API và dùng dữ liệu mới nhất cho cả bảng/danh mục. */
    async function taiTon() {
        if (dangTai || !conHieuLuc() || !form.reportValidity()) return;
        dangTai = true;
        form.querySelector('button').disabled = true;
        danhSach.innerHTML = '';
        thongBao.textContent = 'Đang tải tồn bánh…';
        const thamSo = new URLSearchParams();
        for (const ten of ['tuKhoa', 'maBanh', 'maDanhMuc']) {
            const giaTri = form.elements[ten].value.trim();
            if (giaTri) thamSo.set(ten, giaTri);
        }
        try {
            const ketQua = await traCuuTon(thamSo, huy.signal);
            if (!conHieuLuc()) return;
            const daChon = form.elements.maDanhMuc.value;
            form.elements.maDanhMuc.innerHTML = '<option value="">Tất cả danh mục</option>' + ketQua.cacDanhMuc.map(danhMuc =>
                `<option value="${danhMuc.maDanhMuc}">${esc(danhMuc.tenDanhMuc)}</option>`).join('');
            form.elements.maDanhMuc.value = daChon;
            thongBao.textContent = ketQua.cacBanh.length ? `${ketQua.cacBanh.length} loại bánh phù hợp` : 'Không tìm thấy bánh phù hợp.';
            danhSach.innerHTML = hienThiTon(ketQua.cacBanh, ketQua.cacDanhMuc);
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message + ' Bấm Tra cứu để thử lại.';
        } finally {
            dangTai = false;
            if (conHieuLuc()) form.querySelector('button').disabled = false;
        }
    }
    form.addEventListener('submit', suKien => {
        suKien.preventDefault();
        taiTon();
    }, { signal: huy.signal });
    taiTon();
}
