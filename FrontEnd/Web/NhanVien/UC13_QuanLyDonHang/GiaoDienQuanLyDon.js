import { esc, table } from '../../DungChung/components.js';
import { workspace, pageTitle } from '../../NoiBoDungChung/operations.js';

export const cacTrangThaiDon = {
    CHO_XAC_NHAN: 'Chờ xác nhận', DA_XAC_NHAN: 'Đã xác nhận', DANG_LAM: 'Đang chuẩn bị',
    DANG_GIAO: 'Đang giao', GIAO_THAT_BAI: 'Giao thất bại', HOAN_THANH: 'Hoàn thành', DA_HUY: 'Đã hủy', TU_CHOI: 'Đã từ chối'
};

/** Định dạng số tiền snapshot, giữ phần lẻ thay vì làm tròn COD. */
export function tienDon(soTien) {
    return new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 }).format(soTien) + ' ₫';
}

/** Khung của trang nhân viên, mặc định xem đơn chờ xác nhận. */
export function hienThiKhungQuanLyDon() {
    return workspace(`${pageTitle('Xử lý đơn hàng', 'Tiếp nhận, chuẩn bị và bàn giao những đơn bánh của Lò.')}
        <section class="panel" id="trang-quan-ly-don">
            <form id="loc-don-13" class="filters">
                <div class="form-field"><label for="tu-khoa-don-13">Tìm đơn</label>
                    <input id="tu-khoa-don-13" name="tuKhoa" maxlength="150" placeholder="Mã đơn, người nhận, điện thoại"></div>
                <div class="form-field"><label for="trang-thai-don-13">Trạng thái</label><select id="trang-thai-don-13" name="trangThai">
                    <option value="">Tất cả trạng thái</option>${Object.entries(cacTrangThaiDon).map(([ma, ten]) =>
                        `<option value="${ma}" ${ma === 'CHO_XAC_NHAN' ? 'selected' : ''}>${ten}</option>`).join('')}
                </select></div><button class="btn secondary" type="submit">Tra cứu</button>
            </form>
            <p id="thong-bao-don-13" role="status" aria-live="polite" style="margin:20px 0">Đang tải đơn…</p>
            <div id="danh-sach-don-13"></div>
        </section>`, 'orders');
}

/** Danh sách chỉ lấy đơn thật và mở theo mã định danh từ API. */
export function hienThiDanhSachDon(cacDon) {
    return table(['Mã đơn', 'Người nhận', 'Tổng COD', 'Trạng thái', 'Thao tác'], cacDon.map(({ donHang: don }) => `<tr>
        <td>${esc(don.maDon)}<small class="muted" style="display:block">${esc(new Date(don.thoiDiemTao).toLocaleString('vi-VN'))}</small></td>
        <td>${esc(don.nguoiNhan)}<small style="display:block">${esc(don.soDienThoaiNhan)}</small></td>
        <td>${tienDon(don.tongCOD)}</td><td>${cacTrangThaiDon[don.trangThaiDon]}</td>
        <td><button class="btn secondary small" type="button" data-don-13="${don.maDonHang}">Xem chi tiết</button></td>
    </tr>`));
}

/** Snapshot và lịch sử không được sửa theo hồ sơ khách hoặc giá bánh hiện hành. */
export function hienThiChiTietDon(thongTin) {
    const don = thongTin.donHang;
    const nut = (thaoTac, nhan) => `<button class="btn secondary" type="button" data-thao-tac-don-13="${thaoTac}">${nhan}</button>`;
    let thaoTac = '';
    if (don.trangThaiDon === 'CHO_XAC_NHAN') thaoTac = nut('xac-nhan', 'Xác nhận đơn') + nut('tu-choi', 'Từ chối đơn');
    if (don.trangThaiDon === 'DA_XAC_NHAN') thaoTac = nut('chuan-bi', 'Bắt đầu chuẩn bị');
    if (don.trangThaiDon === 'DANG_LAM') thaoTac = nut('ban-giao', 'Phân công và bàn giao');
    if (don.trangThaiDon === 'GIAO_THAT_BAI') thaoTac = nut('giao-lai', 'Giao lại') + nut('tra-banh', 'Nhận bánh trả về') + nut('huong-xu-ly', 'Ghi hướng xử lý');
    return `<p class="notice">${esc(don.maDon)} · ${cacTrangThaiDon[don.trangThaiDon]}<br>
            ${esc(don.nguoiNhan)} · ${esc(don.soDienThoaiNhan)}<br>${esc(don.diaChiGiaoLucDat)}</p>
        <p style="margin:16px 0">Ghi chú khách: ${esc(don.ghiChu || 'Không có')}</p>
        ${table(['Bánh đã đặt', 'Số lượng', 'Thành tiền', 'Tổng đang giữ trong hệ thống'], don.cacMuc.map(muc =>
            `<tr><td>${esc(muc.tenBanh)}</td><td>${muc.soLuong}</td><td>${tienDon(muc.thanhTien)}</td><td>${thongTin.tongLuongDangGiu[muc.maBanh] ?? '—'}</td></tr>`))}
        <div class="summary-line"><span>Phí giao hàng</span><b>${tienDon(don.phiGiaoHang)}</b></div>
        <div class="summary-line"><span>Tổng COD cần thu</span><b>${tienDon(don.tongCOD)}</b></div>
        <h3 style="margin-top:22px">Các lần giao</h3>
        ${thongTin.cacLanGiao.map(lan => `<p class="notice">Lần ${lan.lanThu} · ${esc(({ DANG_GIAO: 'Đang giao', THAT_BAI: 'Thất bại', THANH_CONG: 'Thành công' })[lan.ketQua])}
            ${lan.lyDoThatBai ? '<br>' + esc(lan.lyDoThatBai) : ''}</p>`).join('') || '<p>Chưa phân công giao.</p>'}
        <h3 style="margin-top:22px">Lịch sử xử lý</h3>
        ${thongTin.lichSu.map(dong => `<p><small>${esc(new Date(dong.thoiDiemChuyen).toLocaleString('vi-VN'))}</small><br>
            ${cacTrangThaiDon[dong.trangThaiDen]} · ${esc(dong.ghiChu || '')}</p>`).join('')}
        <div class="modal-actions" id="thao-tac-don-13">${thaoTac}</div>`;
}

/** Biểu mẫu theo hành động, luôn xác nhận bàn giao/nhận bánh thực tế. */
export function hienThiBieuMauDon(loai, thongTin, nguoiGiao = []) {
    const don = thongTin.donHang;
    const chonNguoiGiao = `<div class="form-field"><label for="nguoi-giao-13">Người giao</label>
        <select id="nguoi-giao-13" name="nguoiGiao" required><option value="">Chọn người giao đang hoạt động</option>
        ${nguoiGiao.map(nguoi => `<option value="${nguoi.maNhanVien}">${esc(nguoi.hoTen)}</option>`).join('')}</select></div>
        <label><input name="daBanGiao" type="checkbox" required> Đã kiểm tra, đóng gói và bàn giao thực tế</label>`;
    const canGhiChu = ['tu-choi', 'tra-banh', 'huong-xu-ly', 'giao-lai'].includes(loai);
    return `<form id="xu-ly-don-13" data-loai="${loai}"><p class="notice">Đơn ${esc(don.maDon)} · ${tienDon(don.tongCOD)}</p>
        ${['ban-giao', 'giao-lai'].includes(loai) ? chonNguoiGiao : ''}
        ${loai === 'tra-banh' ? `<p>Nhập số bánh hư của từng loại. Phần còn lại được bán lại sau kiểm tra.</p>
            ${don.cacMuc.map(muc => `<div class="form-field"><label for="banh-hu-${muc.maBanh}">${esc(muc.tenBanh)} · đã đặt ${muc.soLuong}</label>
                <input id="banh-hu-${muc.maBanh}" data-banh-hu="${muc.maBanh}" type="number" min="0" max="${muc.soLuong}" step="1" value="0" required></div>`).join('')}
            <label><input name="daNhanBanh" type="checkbox" required> Đã nhận và kiểm tra đủ bánh trả về</label>` : ''}
        ${canGhiChu ? `<div class="form-field"><label for="ghi-chu-don-13">${loai === 'tu-choi' ? 'Lý do từ chối' : 'Lý do / hướng xử lý'}</label>
            <textarea id="ghi-chu-don-13" name="ghiChu" maxlength="255" required>${loai === 'giao-lai' ? 'Đã xác minh, tiếp tục giao lại.' : ''}</textarea></div>` :
            `<p>${loai === 'xac-nhan' ? 'Xác nhận tiếp nhận đơn; không giữ tồn thêm lần nữa.' : 'Bắt đầu lấy bánh thành phẩm, kiểm tra và đóng gói.'}</p>`}
        <p id="loi-xu-ly-don-13" role="alert"></p><div class="modal-actions">
            <button class="btn secondary" type="button" data-action="close-modal">Quay lại</button>
            <button class="btn" type="submit" ${['ban-giao', 'giao-lai'].includes(loai) && !nguoiGiao.length ? 'disabled' : ''}>Xác nhận</button>
        </div>${['ban-giao', 'giao-lai'].includes(loai) && !nguoiGiao.length ? '<p>Chưa có người giao phù hợp. Giữ đơn để phân công sau.</p>' : ''}</form>`;
}
