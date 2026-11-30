import { esc, table } from '../../DungChung/components.js';
import { workspace, pageTitle } from '../../NoiBoDungChung/operations.js';

/** Hiển thị tiền với phần lẻ nếu có, tránh làm tròn số thực nhận. */
export function tienCOD(soTien) {
    return soTien == null ? 'Chưa bàn giao' : new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 }).format(soTien) + ' ₫';
}

/** Nhãn kết quả dùng chung cho danh sách và chi tiết. */
export function nhanKetQua(ketQua) {
    return ({ DU_TIEN: 'Đủ tiền', THIEU_TIEN: 'Thiếu tiền', THUA_TIEN: 'Thừa tiền', DANG_XU_LY: 'Đang xử lý' })[ketQua] || 'Chưa bàn giao';
}

/** Khung tra cứu có nhãn, bộ lọc ngày và vùng thông báo riêng. */
export function hienThiKhungCOD() {
    return workspace(`${pageTitle('Bàn giao tiền COD', 'Tra cứu khoản thu và ghi đúng số tiền cửa hàng thực nhận.')}
        <section class="panel" id="trang-cod">
            <form id="loc-cod" class="form-grid">
                <div class="form-field"><label for="cod-tu-ngay">Từ ngày</label><input id="cod-tu-ngay" name="tuNgay" type="date" required></div>
                <div class="form-field"><label for="cod-den-ngay">Đến ngày</label><input id="cod-den-ngay" name="denNgay" type="date" required></div>
                <div class="form-field"><label for="cod-tu-khoa">Mã đơn / người giao</label><input id="cod-tu-khoa" name="tuKhoa" maxlength="150" placeholder="Nhập để tìm kiếm"></div>
                <div class="form-field"><label for="cod-trang-thai">Tình trạng</label><select id="cod-trang-thai" name="trangThai">
                    <option value="all">Tất cả</option><option value="pending">Chưa bàn giao</option>
                    <option value="difference">Có chênh lệch / đang xử lý</option><option value="received">Đã bàn giao</option>
                </select></div>
                <div class="full"><button class="btn" type="submit">Tra cứu</button></div>
            </form>
            <p id="thong-bao-cod" role="status" aria-live="polite" style="margin:20px 0">Đang tải khoản COD…</p>
            <div id="danh-sach-cod"></div>
        </section>`, 'cod');
}

/** Bảng chỉ thao tác trên mã phiếu thật; mọi nội dung API được escape. */
export function hienThiDanhSachCOD(danhSach) {
    return table(['Mã đơn', 'Người giao', 'COD đã thu', 'Đã bàn giao', 'Chênh lệch', 'Kết quả', 'Thao tác'], danhSach.map(khoan => `<tr>
        <td>${esc(khoan.maDon)}</td><td>${esc(khoan.nguoiGiao)}</td>
        <td>${tienCOD(khoan.soTienDaThu)}</td><td>${tienCOD(khoan.soTienBanGiao)}</td>
        <td>${khoan.chenhLech == null ? '—' : tienCOD(khoan.chenhLech)}</td><td>${nhanKetQua(khoan.ketQuaDoiSoat)}</td>
        <td><button type="button" class="btn secondary small" data-khoan-cod="${khoan.maPhieuThu}">${khoan.soTienBanGiao == null ? 'Nhận tiền' : 'Chi tiết'}</button></td>
    </tr>`));
}

/** Chi tiết bàn giao, số đã thu luôn chỉ đọc. */
export function hienThiChiTietCOD(khoan) {
    return `<p class="notice">Đơn ${esc(khoan.maDon)} · ${esc(khoan.nguoiGiao)}</p>
        <div class="summary-line"><span>COD đã thu</span><b>${tienCOD(khoan.soTienDaThu)}</b></div>
        ${khoan.soTienBanGiao == null ? `<form id="nhan-tien-cod">
            <div class="form-field"><label for="cod-thuc-nhan">Số tiền thực nhận (₫)</label>
                <input id="cod-thuc-nhan" name="soTien" type="number" min="0" max="999999999999.99" step="0.01" required></div>
            <label><input type="checkbox" name="daNhanTien" required> Tôi đã nhận và kiểm đếm tiền mặt</label>
            <p class="screen-note">Khoản thiếu hoặc thừa vẫn được ghi nhận để Admin kiểm tra.</p>
            <p id="loi-nhan-tien-cod" role="alert"></p>
            <div class="modal-actions"><button class="btn secondary" type="button" data-action="close-modal">Quay lại</button>
                <button class="btn" type="submit">Ghi nhận bàn giao</button></div></form>` : `
            <div class="summary-line"><span>Cửa hàng nhận</span><b>${tienCOD(khoan.soTienBanGiao)}</b></div>
            <div class="summary-line"><span>Chênh lệch</span><b>${tienCOD(khoan.chenhLech)}</b></div>
            <p>${nhanKetQua(khoan.ketQuaDoiSoat)} · ${esc(khoan.nguoiNhanBanGiao || '')}</p>
            <p>Thời điểm nhận: ${esc(new Date(khoan.thoiDiemBanGiao).toLocaleString('vi-VN'))}</p>
            <p class="notice">${esc(khoan.huongXuLy || 'Chưa có ghi chú xử lý.')}</p>`}`;
}
