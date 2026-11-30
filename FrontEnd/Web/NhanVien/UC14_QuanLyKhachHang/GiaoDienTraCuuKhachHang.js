import { esc, table } from '../../DungChung/components.js';
import { workspace, pageTitle } from '../../NoiBoDungChung/operations.js';
import { cacTrangThaiDon, tienDon } from '../UC13_QuanLyDonHang/GiaoDienQuanLyDon.js';

/** Khung tra cứu chỉ đọc dành riêng cho nhân viên cửa hàng. */
export function hienThiKhungKhachHang() {
    return workspace(`${pageTitle('Tra cứu khách hàng', 'Thông tin liên hệ và lịch sử đặt bánh để hỗ trợ khách hàng.')}
        <section class="panel" id="trang-khach-hang-14">
            <form id="tim-khach-hang-14" class="filters">
                <div class="form-field"><label for="tu-khoa-khach-14">Tìm khách hàng</label>
                    <input id="tu-khoa-khach-14" name="tuKhoa" maxlength="150" placeholder="Họ tên, số điện thoại hoặc mã khách"></div>
                <button class="btn secondary" type="submit">Tìm khách</button>
            </form>
            <p id="thong-bao-khach-14" role="status" aria-live="polite" style="margin:20px 0">Đang tải khách hàng…</p>
            <div id="danh-sach-khach-14"></div>
            <p class="screen-note">Nhân viên chỉ tra cứu thông tin và lịch sử đơn hàng.</p>
        </section>`, 'customers');
}

/** Hiển thị trạng thái truy cập từ cả tài khoản và hồ sơ. */
function trangThaiKhach(khach) {
    if (khach.trangThaiTaiKhoan === 'ACTIVE' && khach.trangThaiHoSo === 'NORMAL') return 'Hoạt động';
    return khach.trangThaiTaiKhoan === 'INACTIVE' ? 'Chưa hoạt động' : 'Đã khóa';
}

/** Bảng dùng mã database, không ghép khách theo tên hoặc dữ liệu mẫu. */
export function hienThiDanhSachKhach(cacKhach) {
    return table(['Khách hàng', 'Liên hệ', 'Số đơn', 'Trạng thái', 'Thao tác'], cacKhach.map(khach => `<tr>
        <td>${esc(khach.hoTen)}<small class="muted" style="display:block">KH${esc(khach.maKhachHang)}</small></td>
        <td>${esc(khach.soDienThoai)}<small class="muted" style="display:block">${esc(khach.email || 'Chưa có email')}</small></td>
        <td>${esc(khach.soDon)}</td><td><span class="pill ${trangThaiKhach(khach) === 'Hoạt động' ? 'green' : 'gray'}">${trangThaiKhach(khach)}</span></td>
        <td><button type="button" class="btn secondary small" data-khach-14="${esc(khach.maKhachHang)}">Xem hồ sơ</button></td>
    </tr>`));
}

/** Hồ sơ và lịch sử đơn là dữ liệu chỉ đọc, mọi chuỗi từ API đều được escape. */
export function hienThiHoSoKhach(hoSo) {
    const khach = hoSo.khachHang;
    return `<h3>${esc(khach.hoTen)}</h3><p class="muted" style="margin:12px 0">KH${esc(khach.maKhachHang)} · ${trangThaiKhach(khach)}</p>
        <p>${esc(khach.soDienThoai)} · ${esc(khach.email || 'Chưa có email')}</p>
        <h3 style="margin:24px 0 16px">Lịch sử đặt bánh</h3>
        ${table(['Mã đơn', 'Ngày đặt', 'Tổng COD', 'Trạng thái'], hoSo.cacDon.map(don => `<tr>
            <td>${esc(don.maDon)}</td><td>${esc(new Date(don.thoiDiemTao).toLocaleString('vi-VN'))}</td>
            <td>${tienDon(don.tongCOD)}</td><td>${esc(cacTrangThaiDon[don.trangThaiDon] || don.trangThaiDon)}</td>
        </tr>`))}`;
}
