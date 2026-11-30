import { layDanhSachBanh, layChiTietBanh } from '../../ApiClients/KhachHang/UC04_XemBanh/KhachXemBanh.js';
import { layKetQuaTimKiem } from '../../ApiClients/KhachHang/UC05_TimKiemBanh/KhachTimKiemBanh.js';
import { hienThiDanhSachBanh } from '../UC05_TimKiemBanh/GiaoDienTimKiemBanh.js';
import {
    hienThiLuoiBanh, hienThiDanhSachTrong, hienThiChiTietBanh,
    hienThiDanhMucTrangChu, ganXuLyAnhBanh
} from './GiaoDienXemBanh.js';
import { esc } from '../../DungChung/components.js';

let yeuCauDangTai;

/** Tải bánh cho trang chủ, menu hoặc chi tiết; không sửa kho dữ liệu mẫu của các UC khác. */
export async function taiDuLieuXemBanh(loaiTrang, maBanh, thamSo = new URLSearchParams()) {
    huyTaiDuLieuXemBanh();
    const khung = document.querySelector('[data-noi-dung-banh]');
    if (!khung) {
        return;
    }

    const boHuy = new AbortController();
    yeuCauDangTai = boHuy;
    const gioiHanCho = setTimeout(() => boHuy.abort('qua-han'), 10000);
    khung.setAttribute('aria-busy', 'true');

    try {
        if (loaiTrang === 'product') {
            const banh = await layChiTietBanh(maBanh, boHuy.signal);
            if (!khung.isConnected || boHuy.signal.aborted) {
                return;
            }

            khung.innerHTML = hienThiChiTietBanh(banh);
            document.title = 'LÒ VI SÓNG — ' + banh.tenBanh;
            ganXuLyAnhBanh(khung);
            await taiBanhGoiY(khung, banh.maBanh, boHuy.signal);
            return;
        }

        const duLieu = loaiTrang === 'menu'
            ? await layKetQuaTimKiem(thamSo, boHuy.signal)
            : await layDanhSachBanh(boHuy.signal);
        if (!khung.isConnected || boHuy.signal.aborted) {
            return;
        }

        if (loaiTrang === 'home') {
            const cacBanhDau = duLieu.cacBanh.slice(0, 4);
            khung.innerHTML = cacBanhDau.length ? hienThiLuoiBanh(cacBanhDau) : hienThiDanhSachTrong();
            const khungDanhMuc = document.querySelector('[data-danh-muc-trang-chu]');
            if (khungDanhMuc) {
                khungDanhMuc.innerHTML = hienThiDanhMucTrangChu(duLieu.cacDanhMuc);
            }
        } else {
            khung.innerHTML = hienThiDanhSachBanh(duLieu, thamSo);
            if (thamSo.get('focus') === 'search') {
                khung.querySelector('#search')?.focus();
            }
        }

        ganXuLyAnhBanh(khung);
    } catch (loi) {
        if (khung.isConnected && boHuy.signal.reason !== 'chuyen-trang') {
            const thongBao = boHuy.signal.aborted ? 'Tải thông tin bánh quá lâu. Vui lòng thử lại.' : loi.message;
            const khongKhaDung = loi.maHttp === 404 || loi.maHttp === 400;
            const loiBoLoc = loaiTrang === 'menu' && khongKhaDung;
            khung.innerHTML = `<section class="empty">
                <span class="empty-illustration" aria-hidden="true"></span>
                <h2>${loiBoLoc ? 'Bộ lọc chưa hợp lệ' : khongKhaDung ? 'Bánh hiện không khả dụng' : 'Chưa tải được thông tin bánh'}</h2>
                <p role="alert" class="muted">${esc(thongBao)}</p>
                ${khongKhaDung
                    ? '<a class="btn" href="#menu">Xem menu bánh</a>'
                    : '<button class="btn" data-action="tai-lai-banh">Thử lại</button>'}
            </section>`;
        }
    } finally {
        clearTimeout(gioiHanCho);
        khung.removeAttribute('aria-busy');
        if (yeuCauDangTai === boHuy) {
            yeuCauDangTai = null;
        }
    }
}

/** Tải gợi ý độc lập; lỗi phần gợi ý không được thay chi tiết bánh đã hiển thị thành trang lỗi. */
async function taiBanhGoiY(khung, maBanhDaChon, tinHieuHuy) {
    try {
        const duLieu = await layDanhSachBanh(tinHieuHuy);
        if (!khung.isConnected || tinHieuHuy.aborted) {
            return;
        }

        const cacBanhKhac = duLieu.cacBanh.filter(banh => banh.maBanh !== maBanhDaChon).slice(0, 4);
        const khungGoiY = khung.querySelector('[data-banh-goi-y]');
        if (khungGoiY && cacBanhKhac.length) {
            khungGoiY.innerHTML = `<div class="section-head"><h2>Bạn cũng có thể thích</h2></div>${hienThiLuoiBanh(cacBanhKhac)}`;
            ganXuLyAnhBanh(khungGoiY);
        }
    } catch {
        // Chi tiết chính đã được tải; phần gợi ý có thể bỏ trống khi lỗi kết nối hoặc đổi trang.
    }
}

/** Hủy chờ phản hồi khi đổi trang để dữ liệu cũ không đè lên trang mới. */
export function huyTaiDuLieuXemBanh() {
    yeuCauDangTai?.abort('chuyen-trang');
    yeuCauDangTai = null;
}
