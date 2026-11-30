import { esc, field, icon, badge } from '../../DungChung/components.js';
import { money } from '../../DungChung/store.js';

/** Mở khung đặt đơn thật, không lấy giỏ hoặc người nhận từ dữ liệu mẫu. */
export function hienThiKhungDatBanh() {
    return `<div class="container"><div class="page-heading">
        <div class="breadcrumb"><a href="#cart">Giỏ bánh</a> / Đặt bánh</div>
        <h1>Gửi bánh đến bạn</h1><p class="muted">Kiểm tra thông tin để Lò giao đúng nơi, trao đúng người.</p>
        </div><div data-noi-dung-dat-banh><p class="panel" role="status">Đang kiểm tra giỏ bánh…</p></div></div>`;
}

/** Dùng hồ sơ và địa chỉ thật để điền ban đầu; địa chỉ khác vẫn được nhập trực tiếp cho đơn này. */
export function hienThiFormDatBanh(xemTruoc, hoSo) {
    const diaChi = hoSo.cacDiaChi.find(muc => muc.laMacDinh) || hoSo.cacDiaChi[0];
    return `<form data-form="dat-banh" class="two-column"><div class="stack">
        <section class="panel"><h2>Thông tin người nhận</h2>
            ${hoSo.cacDiaChi.length ? `<div class="form-field" style="margin-bottom:20px">
                <label for="dia-chi-da-luu">Địa chỉ đã lưu</label><select id="dia-chi-da-luu" data-chon-dia-chi-dat>
                    <option value="">Nhập địa chỉ khác</option>${hoSo.cacDiaChi.map(muc =>
                        `<option value="${Number(muc.maDiaChi)}" ${muc.maDiaChi === diaChi.maDiaChi ? 'selected' : ''}>
                            ${esc(muc.diaChiDayDu)}</option>`).join('')}</select></div>` : ''}
            <div class="form-grid">
                ${field('Người nhận', 'nguoiNhan', diaChi?.nguoiNhan || hoSo.hoTen, { required: true, max: 100, autocomplete: 'name' })}
                ${field('Điện thoại người nhận', 'soDienThoaiNhan', diaChi?.soDienThoaiNhan || hoSo.soDienThoai, {
                    required: true, type: 'tel', max: 15, pattern: '[+]?[0-9]{9,14}', autocomplete: 'tel'
                })}
                ${field('Địa chỉ giao hàng', 'diaChiDayDu', diaChi?.diaChiDayDu || '', { required: true, max: 300, full: true, autocomplete: 'street-address' })}
                ${field('Ghi chú cho cửa hàng', 'ghiChu', '', { textarea: true, full: true, max: 255 })}
            </div></section>
        <section class="panel"><h2>Thanh toán khi nhận bánh</h2>
            <p>Tiền mặt COD. Chưa thu tiền khi bạn đặt đơn.</p>
            <p class="screen-note">Bánh được giữ sau khi đặt thành công. Nhân viên xác nhận đơn trước khi chuẩn bị và giao.</p>
        </section></div>
        <aside class="panel summary"><h2>Đơn bánh của bạn</h2><div data-tom-tat-dat-banh>${hienThiTomTatDatBanh(xemTruoc)}</div>
            <button class="btn full" type="submit">Xác nhận đặt bánh ${icon('arrow')}</button>
            <p data-trang-thai-dat-banh role="status" aria-live="polite"></p>
            <a class="text-link" style="margin-top:18px" href="#cart">Quay lại giỏ bánh</a>
        </aside></form>`;
}

/** Các khoản tiền chỉ hiển thị từ phản hồi máy chủ, không tự tính phí ở FrontEnd. */
export function hienThiTomTatDatBanh(xemTruoc) {
    return `${xemTruoc.cacMuc.map(muc => `<div class="summary-line">
        <span style="overflow-wrap:anywhere">${esc(muc.tenBanh)} × ${muc.soLuong}<small class="muted" style="display:block">${money(muc.donGia)} / bánh</small></span>
        <b>${money(muc.thanhTien)}</b></div>`).join('')}
        <div class="divider"></div>
        <div class="summary-line"><span>Tiền bánh</span><b>${money(xemTruoc.tongTienBanh)}</b></div>
        <div class="summary-line"><span>Phí giao hàng</span><b>${money(xemTruoc.phiGiaoHang)}</b></div>
        <div class="summary-line total"><span>Tổng COD</span><b>${money(xemTruoc.tongCOD)}</b></div>`;
}

/** Hiển thị mã đơn và snapshot lưu thật, nối sang theo dõi UC-08. */
export function hienThiDatBanhThanhCong(don) {
    return `<section class="panel" data-dat-banh-thanh-cong>
        <p class="eyebrow">Lò đã nhận lời hẹn của bạn</p><h2>Đặt bánh thành công</h2>
        <p>Mã đơn: <strong data-ma-don>${esc(don.maDon)}</strong></p>
        <p style="margin:16px 0">${badge(don.trangThaiDon)}</p>
        <p><b>${esc(don.nguoiNhan)}</b> · ${esc(don.soDienThoaiNhan)}</p>
        <p style="overflow-wrap:anywhere">${esc(don.diaChiGiaoLucDat)}</p>
        ${don.ghiChu ? `<p class="notice">${esc(don.ghiChu)}</p>` : ''}
        <div class="divider"></div>
        ${don.cacMuc.map(muc => `<div class="summary-line"><span style="overflow-wrap:anywhere">
            ${esc(muc.tenBanh)} × ${muc.soLuong}</span><b>${money(muc.thanhTien)}</b></div>`).join('')}
        <div class="summary-line"><span>Phí giao hàng</span><b>${money(don.phiGiaoHang)}</b></div>
        <div class="summary-line total"><span>Tổng COD</span><b>${money(don.tongCOD)}</b></div>
        <p class="screen-note">Chưa thu tiền. Thanh toán tiền mặt khi nhận bánh. Giữ mã đơn để tra cứu với cửa hàng.</p>
        <div class="modal-actions"><a class="btn secondary" href="#menu">Tiếp tục xem bánh</a>
            <a class="btn" href="#orders?maDon=${encodeURIComponent(don.maDon)}">Theo dõi đơn hàng ${icon('arrow')}</a></div>
    </section>`;
}
