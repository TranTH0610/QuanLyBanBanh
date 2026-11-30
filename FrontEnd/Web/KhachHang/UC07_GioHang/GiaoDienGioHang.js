import { esc, icon, empty } from '../../DungChung/components.js';
import { money } from '../../DungChung/store.js';
import { hienThiAnhBanh } from '../../DungChung/HienThiAnhBanh.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';

/** Mở khung giỏ thật; khách chưa đăng nhập được hướng tới form dùng chung. */
export function hienThiKhungGioHang() {
    const daDangNhap = layPhienDangNhap()?.vaiTro === 'KHACH_HANG';
    return `<div class="container"><div class="page-heading">
        <div class="breadcrumb"><a href="#home">Trang chủ</a> / Giỏ hàng</div>
        <h1>Giỏ bánh của bạn</h1><p class="muted">Một chút ngọt ngào sắp được gửi đi.</p></div>
        <div data-noi-dung-gio>${daDangNhap
            ? '<p class="panel" role="status">Đang tải giỏ bánh…</p>'
            : empty('Đăng nhập để xem giỏ bánh', 'Giỏ bánh được lưu riêng theo tài khoản của bạn.',
                '#login?next=cart', 'Đăng nhập')}</div></div>`;
}

/** Hiển thị các mục thật, cảnh báo khả dụng và tổng do API cung cấp. */
export function hienThiGioHang(gio) {
    if (!gio.cacMuc.length) {
        return empty('Giỏ bánh đang trống', 'Ghé menu để tìm chiếc bánh bạn yêu thích nhé.');
    }

    return `<div class="two-column gio-hang-that"><section class="panel">
        <h2>Những chiếc bánh đã chọn</h2>
        ${gio.cacMuc.map(hienThiMucGio).join('')}
        <a class="text-link" href="#menu">Tiếp tục chọn bánh ${icon('arrow')}</a>
        </section><aside class="panel summary"><h2>Tóm tắt giỏ bánh</h2>
            <div class="summary-line"><span>Số lượng</span><b>${gio.tongSoLuong} bánh</b></div>
            <div class="summary-line total"><span>Tạm tính</span><b>${money(gio.tongTienTamTinh)}</b></div>
            <p class="screen-note">Giá và số lượng được kiểm tra lại khi đặt đơn. Thêm vào giỏ chưa giữ bánh.</p>
            ${gio.cacMuc.some(muc => muc.canhBao)
                ? '<button class="btn full" disabled>Vui lòng điều chỉnh giỏ</button>'
                : '<a class="btn full" href="#checkout">Tiến hành đặt bánh</a>'}
        </aside></div>`;
}

/** Mỗi mục có form sửa riêng để lỗi không làm mất số lượng đang nhập. */
function hienThiMucGio(muc) {
    const maBanh = Number(muc.maBanh);
    return `<article class="muc-gio-that" data-muc-gio="${maBanh}">
        <div class="anh-muc-gio">${hienThiAnhBanh(muc)}</div>
        <div class="thong-tin-muc-gio"><h3><a href="#product/${maBanh}">${esc(muc.tenBanh)}</a></h3>
            <p class="price">${money(muc.donGiaTamTinh)} <span class="muted">/ bánh</span></p>
            <p class="product-meta">${muc.conKhaDung ? 'Còn ' + muc.soLuongKhaDung + ' bánh khả dụng' : 'Hiện không khả dụng'}</p>
            ${muc.canhBao ? `<p class="canh-bao-gio">${esc(muc.canhBao)}</p>` : ''}
            <form data-form="doi-so-luong-that" data-id="${maBanh}" class="bieu-mau-so-luong">
                <label for="so-luong-${maBanh}">Số lượng</label>
                <input id="so-luong-${maBanh}" name="soLuong" type="number" min="1" step="1" required
                    max="${Math.max(1, muc.soLuongKhaDung)}" value="${muc.soLuong}" ${muc.conKhaDung ? '' : 'disabled'}>
                <button class="btn secondary small" ${muc.conKhaDung ? '' : 'disabled'}>Cập nhật</button>
            </form>
        </div>
        <div class="thanh-tien-muc-gio"><b>${money(muc.thanhTien)}</b>
            <button class="btn ghost small" data-action="xoa-banh-that" data-id="${maBanh}"
                aria-label="Xóa ${esc(muc.tenBanh)} khỏi giỏ">${icon('trash')} Xóa</button>
        </div>
    </article>`;
}
