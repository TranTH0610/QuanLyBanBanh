import { esc, badge, empty, field } from '../../DungChung/components.js';
import { money, date } from '../../DungChung/store.js';

/** Khung tải đơn thật; không đọc danh sách đơn mẫu trong trình duyệt. */
export function hienThiKhungTheoDoiDon() {
    return `<div class="container"><div class="page-heading">
        <div class="breadcrumb"><a href="#home">Trang chủ</a> / Đơn hàng của tôi</div>
        <h1>Những chiếc bánh đã hẹn</h1><p class="muted">Theo dõi đơn bánh và lịch sử xử lý của bạn.</p>
        </div><div data-noi-dung-theo-doi-don aria-live="polite">
            <p class="panel" role="status">Đang tải đơn hàng…</p></div></div>`;
}

/** Hiển thị bốn thông tin trong danh sách theo đặc tả; lọc trên dữ liệu đúng chủ từ API. */
export function hienThiDanhSachDon(cacDon, trangThai) {
    const cacLoc = [['all', 'Tất cả'], ['CHO_XAC_NHAN', 'Chờ xác nhận'], ['DA_XAC_NHAN', 'Đã xác nhận'],
        ['DANG_LAM', 'Đang chuẩn bị'], ['DANG_GIAO', 'Đang giao'], ['GIAO_THAT_BAI', 'Giao thất bại'],
        ['HOAN_THANH', 'Hoàn thành'], ['DA_HUY', 'Đã hủy'], ['TU_CHOI', 'Đã từ chối']];
    const cacDonHienThi = cacDon.filter(don => trangThai === 'all' || don.trangThaiDon === trangThai);
    return `<nav class="chips" aria-label="Lọc trạng thái đơn">${cacLoc.map(([ma, ten]) =>
        `<a class="chip ${ma === trangThai ? 'active' : ''}" href="#orders?status=${ma}">${ten}</a>`).join('')}</nav>
        ${cacDonHienThi.length ? cacDonHienThi.map(don => `<article class="order-card" data-don-hang>
            <div class="flex between wrap"><div><h2 style="overflow-wrap:anywhere">#${esc(don.maDon)}</h2>
                <p class="muted">Đặt ngày ${date(don.thoiDiemTao)}</p></div>${badge(don.trangThaiDon)}</div>
            <div class="flex between wrap" style="margin-top:20px"><p>Tổng COD <b class="price">${money(don.tongCOD)}</b></p>
                <a class="btn secondary small" href="#orders?maDon=${encodeURIComponent(don.maDon)}">Xem chi tiết</a>
            </div></article>`).join('') : empty('Chưa có đơn phù hợp', 'Đơn bánh của bạn sẽ xuất hiện tại đây.')}`;
}

/** Hiển thị thông tin chụp lúc đặt và toàn bộ lịch sử thật, chỉ cho hủy đơn chờ. */
export function hienThiChiTietDon(ketQua) {
    const don = ketQua.donHang;
    return `<a class="text-link" href="#orders">← Tất cả đơn hàng</a>
        <article class="panel" data-chi-tiet-don style="margin-top:20px;overflow-wrap:anywhere">
            <div class="flex between wrap"><div><h2>#${esc(don.maDon)}</h2>
                <p class="muted">Đặt ngày ${date(don.thoiDiemTao)}</p></div>${badge(don.trangThaiDon)}</div>
            <div class="divider"></div><h3>Thông tin nhận bánh</h3>
            <p>${esc(don.nguoiNhan)} · ${esc(don.soDienThoaiNhan)}</p><p>${esc(don.diaChiGiaoLucDat)}</p>
            ${don.ghiChu ? `<p class="notice">${esc(don.ghiChu)}</p>` : ''}
            <div class="divider"></div><h3>Bánh đã đặt</h3>
            ${don.cacMuc.map(muc => `<div class="summary-line"><span>${esc(muc.tenBanh)} × ${muc.soLuong}
                <small class="muted" style="display:block">${money(muc.donGia)} / bánh</small></span>
                <b>${money(muc.thanhTien)}</b></div>`).join('')}
            <div class="summary-line"><span>Phí giao hàng</span><b>${money(don.phiGiaoHang)}</b></div>
            <div class="summary-line total"><span>Tổng COD</span><b>${money(don.tongCOD)}</b></div>
            <div class="divider"></div><h3>Lịch sử xử lý</h3>
            ${ketQua.lichSu.length ? ketQua.lichSu.map(muc => `<div class="history-row">
                ${badge(muc.trangThaiDen)}<small>${date(muc.thoiDiemChuyen)} · ${esc(muc.ghiChu || 'Cập nhật trạng thái đơn.')}</small>
                </div>`).join('') : '<p class="muted">Chưa có lịch sử xử lý.</p>'}
            <div class="modal-actions"><button class="btn secondary" data-action="tai-lai-don">Tải lại trạng thái</button>
                ${don.trangThaiDon === 'CHO_XAC_NHAN' ? '<button class="btn" data-action="hoi-huy-don">Hủy đơn</button>' : ''}
            </div><p class="screen-note">Bạn chỉ có thể tự hủy khi đơn đang chờ xác nhận.</p>
        </article>`;
}

/** Hộp xác nhận sử dụng lý do mặc định; khách có thể sửa trước khi gửi. */
export function hienThiXacNhanHuyDon(maDon) {
    return `<form data-form="huy-don-that"><p>Bạn muốn hủy đơn <b>${esc(maDon)}</b>?
        Lượng bánh đang giữ sẽ được giải phóng sau khi hủy thành công.</p>
        ${field('Lý do hủy', 'lyDo', 'Khách hàng hủy đơn khi chờ xác nhận.', { max: 255, required: true })}
        <div class="modal-actions"><button class="btn secondary" type="button" data-action="close-modal">Quay lại</button>
            <button class="btn" type="submit">Xác nhận hủy đơn</button></div></form>`;
}
