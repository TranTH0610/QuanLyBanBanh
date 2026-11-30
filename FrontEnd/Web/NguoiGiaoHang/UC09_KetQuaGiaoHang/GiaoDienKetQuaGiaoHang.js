import { brand, icon, esc, badge, field, stat } from '../../DungChung/components.js';
import { shortTime } from '../../DungChung/store.js';

/** Khung giao hàng riêng, giữ bố cục hồng–trắng và nhận tên từ phiên thật. */
export function hienThiKhungGiaoHang(tenDangNhap) {
    return `<header class="site-header"><div class="container main-nav">${brand()}
        <button type="button" class="btn secondary small" data-action="customer-logout">Đăng xuất</button></div></header>
        <main id="main" tabindex="-1" class="delivery-layout"><div class="delivery-title"><div>
            <p class="eyebrow">Sẵn sàng một hành trình ngọt ngào</p><h1>Chào ${esc(tenDangNhap)}, giao bánh thôi!</h1>
            <p>Đơn được phân công và kết quả giao hàng của bạn.</p></div><div class="profile-avatar">GH</div></div>
            <div data-noi-dung-giao-hang aria-live="polite"><p class="panel" role="status">Đang tải phân công…</p></div>
        </main>`;
}

/** Lọc theo kết quả của từng lần giao, không lấy trạng thái mới của lần giao khác để ghi đè lịch sử. */
export function hienThiDanhSachGiaoHang(cacLan, boLoc) {
    const cacLoc = [['DANG_GIAO', 'Đang giao'], ['THANH_CONG', 'Thành công'], ['THAT_BAI', 'Thất bại'], ['all', 'Tất cả']];
    const cacLanHienThi = cacLan.filter(lan => boLoc === 'all' || lan.ketQuaLanGiao === boLoc);
    const dangGiao = cacLan.filter(lan => lan.choPhepCapNhat);
    return `<div class="stats" style="grid-template-columns:repeat(2,minmax(0,1fr))">
        ${stat('Đơn đang giao', dangGiao.length, 'Đã nhận bàn giao từ cửa hàng', 'truck')}
        ${stat('COD cần thu', dinhDangTien(dangGiao.reduce((tong, lan) => tong + lan.donHang.tongCOD, 0)), 'Thu đúng tiền mặt của từng đơn', 'wallet')}
        </div><nav class="chips" aria-label="Lọc kết quả giao">${cacLoc.map(([ma, ten]) =>
            `<a class="chip ${ma === boLoc ? 'active' : ''}" href="#driver?status=${ma}">${ten}</a>`).join('')}</nav>
        <div class="flex between wrap" style="margin-bottom:16px"><p class="muted">${cacLanHienThi.length} lần giao phù hợp</p>
            <button class="btn secondary small" data-action="tai-lai-giao-hang">Tải lại phân công</button></div>
        ${cacLanHienThi.length ? cacLanHienThi.map(lan => hienThiTheLanGiao(lan)).join('') :
            '<section class="empty"><h2>Chưa có đơn được phân công phù hợp</h2><p class="muted">Phân công của bạn sẽ xuất hiện tại đây.</p></section>'}`;
}

/** Thẻ phân công dùng snapshot nhận hàng, ghi nhận thu thật và nút phù hợp trạng thái. */
function hienThiTheLanGiao(lan) {
    const don = lan.donHang;
    const trangThai = { DANG_GIAO: 'DANG_GIAO', THANH_CONG: 'HOAN_THANH', THAT_BAI: 'GIAO_THAT_BAI' }[lan.ketQuaLanGiao];
    return `<article class="delivery-card" data-lan-giao="${lan.maLanGiao}" style="overflow-wrap:anywhere">
        <div class="flex between wrap"><div><h2>#${esc(don.maDon)}</h2>
            <p class="muted">Lần giao ${lan.lanThu} · ${shortTime(lan.thoiDiemBanGiao)}</p></div>${badge(trangThai)}</div>
        <div class="delivery-address">${icon('pin')}<div><b>${esc(don.nguoiNhan)}</b><p>${esc(don.diaChiGiaoLucDat)}</p>
            <a class="text-link" href="tel:${esc(don.soDienThoaiNhan)}">${esc(don.soDienThoaiNhan)}</a></div></div>
        <p class="notice">${don.cacMuc.map(muc => `${esc(muc.tenBanh)} × ${muc.soLuong}`).join(' · ')}</p>
        ${lan.lyDoThatBai ? `<p class="error">Lý do: ${esc(lan.lyDoThatBai)}</p>` : ''}
        <div class="cod-amount"><span>${lan.soTienDaThu != null ? 'Tiền mặt đã thu' : 'Tổng COD của đơn'}</span>
            <strong>${dinhDangTien(lan.soTienDaThu ?? don.tongCOD)}</strong></div>
        <button class="btn secondary small" data-action="xem-lan-giao" data-id="${lan.maLanGiao}">Xem chi tiết</button>
        ${lan.choPhepCapNhat ? `<div class="delivery-actions">
            <button class="btn secondary" data-action="bao-giao-that-bai" data-id="${lan.maLanGiao}">Giao thất bại</button>
            <button class="btn" data-action="bao-giao-thanh-cong" data-id="${lan.maLanGiao}">Đã giao & thu đủ COD</button></div>` : ''}
        </article>`;
}

/** Chi tiết lưu lúc đặt, gồm giá bánh, ghi chú và kết quả lần giao đang chọn. */
export function hienThiChiTietGiaoHang(lan) {
    const don = lan.donHang;
    return `<div style="overflow-wrap:anywhere"><h3>#${esc(don.maDon)} · Lần ${lan.lanThu}</h3>
        <p>${esc(don.nguoiNhan)} · ${esc(don.soDienThoaiNhan)}</p><p>${esc(don.diaChiGiaoLucDat)}</p>
        ${don.ghiChu ? `<p class="notice">${esc(don.ghiChu)}</p>` : ''}
        <div class="divider"></div>${don.cacMuc.map(muc => `<div class="summary-line"><span>${esc(muc.tenBanh)} × ${muc.soLuong}
            <small style="display:block">${dinhDangTien(muc.donGia)} / bánh</small></span><b>${dinhDangTien(muc.thanhTien)}</b></div>`).join('')}
        <div class="summary-line"><span>Phí giao hàng</span><b>${dinhDangTien(don.phiGiaoHang)}</b></div>
        <div class="summary-line total"><span>Tổng COD</span><b>${dinhDangTien(don.tongCOD)}</b></div>
        ${lan.lyDoThatBai ? `<p class="error">${esc(lan.lyDoThatBai)}</p>` : ''}
        ${lan.thoiDiemKetQua ? `<p class="screen-note">Ghi nhận lúc ${shortTime(lan.thoiDiemKetQua)}</p>` : ''}</div>`;
}

/** Form xác nhận thực tế; số tiền nhập bằng tay để người giao kiểm đếm trước khi gửi. */
export function hienThiXacNhanThanhCong(lan) {
    return `<form data-form="giao-thanh-cong-that" data-id="${lan.maLanGiao}">
        ${hienThiChiTietGiaoHang(lan)}
        ${field('Số tiền mặt thực tế đã thu (₫)', 'soTienThu', '', { type: 'number', min: 0, step: '0.01', required: true })}
        <label><input type="checkbox" name="daGiaoVaThuTien" required> Tôi đã giao bánh và kiểm đếm đủ tiền mặt</label>
        <div class="modal-actions"><button class="btn secondary" type="button" data-action="close-modal">Quay lại</button>
            <button class="btn" type="submit">Xác nhận hoàn thành</button></div></form>`;
}

/** Form thất bại yêu cầu lý do, không có trường nhập tiền hoặc thay đổi tồn. */
export function hienThiXacNhanThatBai(lan) {
    return `<form data-form="giao-that-bai-that" data-id="${lan.maLanGiao}">
        <p>Ghi nhận giao thất bại cho đơn <b>${esc(lan.donHang.maDon)}</b>, lần ${lan.lanThu}.</p>
        <div class="form-field"><label for="ly-do-giao">Lý do giao thất bại *</label>
            <textarea id="ly-do-giao" name="lyDo" maxlength="255" required></textarea></div>
        <div class="modal-actions"><button class="btn secondary" type="button" data-action="close-modal">Quay lại</button>
            <button class="btn" type="submit">Lưu kết quả thất bại</button></div></form>`;
}

/** Giữ chính xác phần lẻ DECIMAL(14,2) để số hiển thị khớp số tiền phải xác nhận. */
function dinhDangTien(soTien) {
    return new Intl.NumberFormat('vi-VN', {
        style: 'currency',
        currency: 'VND',
        minimumFractionDigits: Number.isInteger(soTien) ? 0 : 2,
        maximumFractionDigits: 2
    }).format(soTien);
}
