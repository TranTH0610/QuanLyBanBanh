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
export function checkout(){if(!state.cart.length)return `<div class="container section">${empty('Bạn chưa chọn bánh','Thêm bánh vào giỏ trước khi đặt hàng nhé.')}</div>`;if(!state.customerSession)return `<div class="container section">${empty('Đăng nhập để đặt bánh','Đăng nhập giúp bạn theo dõi và quản lý đơn hàng.','#login?next=checkout','Đăng nhập')}</div>`;const c=customer(1);return `<div class="container"><div class="page-heading"><div class="breadcrumb"><a href="#cart">Giỏ hàng</a> / Đặt bánh</div><h1>Gửi bánh đến bạn</h1><p class="muted">Kiểm tra thông tin để Lò giao đúng nơi, trao đúng người.</p></div><form data-form="checkout" class="two-column"><div class="stack"><section class="panel"><h2>Thông tin người nhận</h2><div class="form-grid">${field('Họ và tên người nhận','recipient',c.name,{required:true,max:100,autocomplete:'name'})}${field('Số điện thoại','phone',c.phone,{type:'tel',required:true,max:15,pattern:'[0-9+ ]{9,15}',autocomplete:'tel'})}${field('Địa chỉ giao hàng','address',c.address,{required:true,full:true,max:300,autocomplete:'street-address'})}${field('Ghi chú cho cửa hàng','note','',{full:true,textarea:true,hint:'Thông tin hỗ trợ giao nhận; bánh được bán theo mẫu thành phẩm.'})}</div></section><section class="panel"><h2>Phương thức thanh toán</h2><label class="radio-box"><input type="radio" checked name="payment" value="COD"><span><b>Tiền mặt khi nhận bánh (COD)</b><p>Thanh toán đủ số tiền cho người giao hàng sau khi nhận bánh.</p></span></label></section></div><aside class="panel summary"><h2>Đơn bánh của bạn</h2>${state.cart.map(i=>{const p=product(i.productId);return `<div class="summary-line"><span>${esc(p.name)} × ${i.qty}</span><b>${money(p.price*i.qty)}</b></div>`}).join('')}<div class="divider"></div><div class="summary-line"><span>Tạm tính</span><span>${money(cartTotal())}</span></div><div class="summary-line"><span>Phí giao hàng minh họa</span><span>${money(25000)}</span></div><div class="summary-line total"><span>Tổng COD</span><span>${money(cartTotal()+25000)}</span></div><button class="btn full" type="submit">Xác nhận đặt bánh ${icon('arrow')}</button><p class="screen-note">Chưa thu tiền lúc đặt. Đơn sẽ chờ nhân viên xác nhận. Bản thiết kế sử dụng phí giao minh họa cố định.</p></aside></form></div>`}
export function orders(params){const filter=params.get('status')||'all';const items=state.orders.filter(o=>o.customerId===1&&(filter==='all'||o.status===filter));return `<div class="container"><div class="page-heading"><div class="breadcrumb"><a href="#home">Trang chủ</a> / Đơn hàng của tôi</div><h1>Những chiếc bánh đã hẹn</h1><p class="muted">Theo dõi hành trình từ căn bếp Lò Vi Sóng đến bạn.</p></div><div class="chips">${[['all','Tất cả đơn'],['CHO_XAC_NHAN','Chờ xác nhận'],['DANG_GIAO','Đang giao'],['HOAN_THANH','Hoàn thành'],['DA_HUY','Đã hủy']].map(([s,label])=>`<a class="chip ${s===filter?'active':''}" href="#orders?status=${s}">${label}</a>`).join('')}</div>${items.length?items.map(o=>`<article class="order-card"><div class="flex between"><div><h3>#${o.code}</h3><p class="muted" style="font-size:11px;margin-top:5px">Đặt ngày ${date(o.created)}</p></div>${badge(o.status)}</div>${o.items.map(i=>`<div class="order-item"><img src="${image(i.image)}" alt="${esc(i.name)}" width="58" height="58"><div><b style="font-size:13px">${esc(i.name)}</b><p class="muted">${i.qty} bánh · ${money(i.price)}</p></div></div>`).join('')}${timeline(o)}<div class="flex between wrap"><div><span class="muted" style="font-size:12px">Tổng COD</span> <b class="price">${money(o.total)}</b></div><div class="flex"><button class="btn secondary small" data-action="order-detail" data-id="${o.id}">Xem chi tiết</button>${o.status==='CHO_XAC_NHAN'?`<button class="btn ghost small" data-action="cancel-order" data-id="${o.id}">Hủy đơn</button>`:''}</div></div></article>`).join(''):empty('Chưa có đơn phù hợp','Các đơn bánh của bạn sẽ xuất hiện tại đây.')}</div>`}
export function orderDetail(id){const o=order(id);if(!o)return '';return `<div class="flex between">${badge(o.status)}<b class="price">${money(o.total)}</b></div><div class="divider"></div><p><b>${esc(o.recipient)}</b> · ${esc(o.phone)}</p><p class="muted" style="font-size:13px;margin-top:8px">${esc(o.address)}</p>${o.note?`<p class="notice" style="margin-top:12px">${esc(o.note)}</p>`:''}<div class="divider"></div>${o.items.map(i=>`<div class="summary-line"><span>${esc(i.name)} × ${i.qty}</span><b>${money(i.price*i.qty)}</b></div>`).join('')}<div class="summary-line"><span>Phí giao hàng</span><b>${money(o.fee)}</b></div><div class="divider"></div><h3 style="margin-bottom:15px">Lịch sử đơn hàng</h3>${history(o)}`}
/** Mở khung UC-03; dữ liệu hồ sơ được tải riêng qua API của chủ phiên. */
export function profile() {
    return hienThiKhungThongTinCaNhan();
}
/** Chọn form đăng nhập UC-01 hoặc đăng ký UC-02 đã nối API. */
export function auth(register = false, role = 'customer') {
    return register ? hienThiDangKy() : hienThiDangNhap(role);
}
