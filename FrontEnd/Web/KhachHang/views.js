import { hienThiKhungTheoDoiDon } from './UC08_TheoDoiVaHuyDon/GiaoDienTheoDoiVaHuyDon.js';
import { hienThiKhungDatBanh } from './UC06_DatBanh/GiaoDienDatBanh.js';
import { hienThiKhungGioHang } from './UC07_GioHang/GiaoDienGioHang.js';
import {hienThiTrangChu, hienThiKhungXemBanh} from './UC04_XemBanh/GiaoDienXemBanh.js';
import {hienThiKhungThongTinCaNhan} from './UC03_ThongTinCaNhan/GiaoDienThongTinCaNhan.js';
import {hienThiDangKy} from './UC02_DangKy/GiaoDienDangKy.js';
import {hienThiDangNhap} from '../DungChung/UC01_DangNhap/GiaoDienDangNhap.js';
import {state,available,product,customer,cartTotal,money,image,date,order,statuses} from '../DungChung/store.js';
import {icon,field,empty,esc,quantity,badge,timeline,history} from '../DungChung/components.js';

/** Mở trang chủ với phần bánh thật được tải qua UC-04. */
export function home() {
    return hienThiTrangChu();
}

/** Mở khung menu; bộ tải UC-04 sẽ cung cấp danh sách từ API. */
export function menu() {
    return hienThiKhungXemBanh();
}

/** Mở khung chi tiết; không tìm bánh theo mã trong dữ liệu mẫu. */
export function detail() {
    return hienThiKhungXemBanh(true);
}
/** Mở giỏ thật; dữ liệu được tải theo phiên khách hàng. */
export function cart() {
    return hienThiKhungGioHang();
}
/** Mở đặt đơn UC-06 bằng giỏ và thông tin thật từ API. */
export function checkout() {
    return hienThiKhungDatBanh();
}
/** Mở danh sách hoặc chi tiết đơn thật của UC-08. */
export function orders() {
    return hienThiKhungTheoDoiDon();
}
export function orderDetail(id){const o=order(id);if(!o)return '';return `<div class="flex between">${badge(o.status)}<b class="price">${money(o.total)}</b></div><div class="divider"></div><p><b>${esc(o.recipient)}</b> · ${esc(o.phone)}</p><p class="muted" style="font-size:13px;margin-top:8px">${esc(o.address)}</p>${o.note?`<p class="notice" style="margin-top:12px">${esc(o.note)}</p>`:''}<div class="divider"></div>${o.items.map(i=>`<div class="summary-line"><span>${esc(i.name)} × ${i.qty}</span><b>${money(i.price*i.qty)}</b></div>`).join('')}<div class="summary-line"><span>Phí giao hàng</span><b>${money(o.fee)}</b></div><div class="divider"></div><h3 style="margin-bottom:15px">Lịch sử đơn hàng</h3>${history(o)}`}
/** Mở khung UC-03; dữ liệu hồ sơ được tải riêng qua API của chủ phiên. */
export function profile() {
    return hienThiKhungThongTinCaNhan();
}
/** Chọn form đăng nhập UC-01 hoặc đăng ký UC-02 đã nối API. */
export function auth(register = false, role = 'customer') {
    return register ? hienThiDangKy() : hienThiDangNhap(role);
}
