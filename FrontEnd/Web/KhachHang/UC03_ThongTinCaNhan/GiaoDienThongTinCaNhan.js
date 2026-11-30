import { esc, field, icon } from '../../DungChung/components.js';

/** Dựng khung hồ sơ với trạng thái tải; không hiển thị khách hoặc địa chỉ mẫu. */
export function hienThiKhungThongTinCaNhan() {
    return `<div class="container">
        <div class="page-heading">
            <h1>Góc nhỏ của bạn</h1>
            <p class="muted">Thông tin liên hệ để những chiếc bánh tìm đúng chủ nhân.</p>
        </div>
        <div data-noi-dung-ho-so aria-busy="true">
            <p class="panel" role="status">Đang tải thông tin cá nhân…</p>
        </div>
    </div>`;
}

/** Hiển thị liên hệ và địa chỉ từ API, giữ bố cục hồng–trắng đã thiết kế. */
export function hienThiThongTinCaNhan(hoSo) {
    const tenVietTat = hoSo.hoTen.trim().split(/\s+/).slice(-2)
        .map(phanTen => phanTen[0] || '').join('').toUpperCase();

    return `<div class="two-column">
        <div class="stack">
            <form class="panel" data-form="profile">
                <div class="flex" style="margin-bottom:25px">
                    <div class="profile-avatar">${esc(tenVietTat)}</div>
                    <div><h2 style="margin-bottom:5px">${esc(hoSo.hoTen)}</h2>
                        <p class="muted" style="font-size:12px">Khách hàng Lò Vi Sóng</p></div>
                </div>
                <div class="form-grid">
                    ${field('Họ và tên', 'hoTen', hoSo.hoTen, {
                        required: true, max: 100, autocomplete: 'name'
                    })}
                    ${field('Số điện thoại', 'soDienThoai', hoSo.soDienThoai, {
                        type: 'tel', required: true, max: 15, pattern: '[+]?[0-9]{9,14}', autocomplete: 'tel'
                    })}
                    ${field('Email (không bắt buộc)', 'email', hoSo.email || '', {
                        type: 'email', full: true, max: 254, autocomplete: 'email'
                    })}
                </div>
                ${hienThiDiaChiCapNhat(hoSo)}
                <p data-luu-ho-so-status role="status" aria-live="polite"></p>
                <div class="modal-actions"><button class="btn" type="submit">
                    ${hoSo.cacDiaChi.length ? 'Lưu hồ sơ và địa chỉ' : 'Lưu thông tin'}</button></div>
            </form>
            <section class="panel" aria-labelledby="tieu-de-dia-chi">
                <div class="flex between wrap" style="margin-bottom:20px">
                    <h2 id="tieu-de-dia-chi">Địa chỉ giao hàng</h2>
                    <button class="btn secondary small" data-action="them-dia-chi">Thêm địa chỉ</button>
                </div>
                <div class="stack">
                    ${hoSo.cacDiaChi.length
                        ? hoSo.cacDiaChi.map(hienThiDiaChi).join('')
                        : '<p class="muted">Bạn chưa lưu địa chỉ giao hàng nào.</p>'}
                </div>
            </section>
        </div>
        <aside class="panel" style="align-self:start">
            <h2>Đơn bánh của tôi</h2>
            <p class="muted" style="font-size:13px">Cập nhật hồ sơ không làm thay đổi thông tin nhận hàng trong đơn cũ.</p>
            <a class="text-link" href="#orders">Xem đơn hàng ${icon('arrow')}</a>
            <div class="divider"></div>
            <button class="btn secondary full" data-action="customer-logout">${icon('logout')} Đăng xuất</button>
        </aside>
    </div>`;
}

/** Cho chọn địa chỉ đã lưu để sửa cùng liên hệ trong một yêu cầu UC-03.2. */
function hienThiDiaChiCapNhat(hoSo) {
    if (!hoSo.cacDiaChi.length) {
        return '<p class="screen-note">Bạn chưa có địa chỉ đã lưu. Chọn Thêm địa chỉ ở bên dưới để lưu địa chỉ đầu tiên.</p>';
    }

    const daChon = hoSo.cacDiaChi.find(diaChi => diaChi.laMacDinh) || hoSo.cacDiaChi[0];
    return `<div class="divider"></div><h3>Địa chỉ cập nhật cùng hồ sơ</h3>
        <div class="form-field" style="margin-top:16px">
            <label for="maDiaChiHoSo">Chọn địa chỉ giao hàng</label>
            <select id="maDiaChiHoSo" name="maDiaChiHoSo">${hoSo.cacDiaChi.map(diaChi =>
                `<option value="${Number(diaChi.maDiaChi)}" ${diaChi.maDiaChi === daChon.maDiaChi ? 'selected' : ''}>
                    ${esc(diaChi.diaChiDayDu)}</option>`).join('')}</select>
        </div>
        <div class="form-grid" style="margin-top:18px">
            ${field('Người nhận', 'nguoiNhanHoSo', daChon.nguoiNhan, { required: true, max: 100 })}
            ${field('Điện thoại người nhận', 'soDienThoaiNhanHoSo', daChon.soDienThoaiNhan, {
                type: 'tel', required: true, max: 15, pattern: '[+]?[0-9]{9,14}'
            })}
            ${field('Địa chỉ giao hàng', 'diaChiDayDuHoSo', daChon.diaChiDayDu, {
                required: true, full: true, max: 300
            })}
        </div><label style="margin-top:16px"><input type="checkbox" name="datLamMacDinhHoSo"
            ${daChon.laMacDinh ? 'checked disabled' : ''}> Đặt làm địa chỉ mặc định</label>
        <p class="screen-note">Liên hệ và địa chỉ đang chọn được lưu cùng nhau.</p>`;
}

/** Hiển thị một địa chỉ; dữ liệu người nhập luôn được escape trước khi đưa vào HTML. */
function hienThiDiaChi(diaChi) {
    return `<article class="panel" data-ma-dia-chi="${Number(diaChi.maDiaChi)}">
        <div class="flex between wrap">
            <b>${esc(diaChi.nguoiNhan)}</b>
            ${diaChi.laMacDinh ? '<span class="pill green">Mặc định</span>' : ''}
        </div>
        <p class="muted" style="margin-top:8px">${esc(diaChi.soDienThoaiNhan)}</p>
        <p style="margin-top:8px;overflow-wrap:anywhere">${esc(diaChi.diaChiDayDu)}</p>
        <button class="btn secondary small" style="margin-top:14px"
                data-action="sua-dia-chi" data-id="${Number(diaChi.maDiaChi)}">Chỉnh sửa</button>
    </article>`;
}

/** Dựng form thêm/sửa địa chỉ; địa chỉ đầu tiên luôn được chọn mặc định. */
export function hienThiBieuMauDiaChi(hoSo, diaChi = null) {
    const laDiaChiDauTien = hoSo.cacDiaChi.length === 0;
    const dangMacDinh = diaChi?.laMacDinh || laDiaChiDauTien;

    return `<form data-form="dia-chi-ca-nhan" data-id="${diaChi?.maDiaChi || ''}">
        ${field('Người nhận', 'nguoiNhan', diaChi?.nguoiNhan || hoSo.hoTen, {
            required: true, max: 100, autocomplete: 'name'
        })}
        ${field('Số điện thoại người nhận', 'soDienThoaiNhan', diaChi?.soDienThoaiNhan || hoSo.soDienThoai, {
            type: 'tel', required: true, max: 15, pattern: '[+]?[0-9]{9,14}', autocomplete: 'tel'
        })}
        <div class="form-field">
            <label for="diaChiDayDu">Địa chỉ giao hàng <span aria-hidden="true">*</span></label>
            <textarea id="diaChiDayDu" name="diaChiDayDu" required maxlength="300"
                      autocomplete="street-address">${esc(diaChi?.diaChiDayDu || '')}</textarea>
        </div>
        <label style="margin-top:16px">
            <input type="checkbox" name="datLamMacDinh" ${dangMacDinh ? 'checked disabled' : ''}>
            Đặt làm địa chỉ mặc định
        </label>
        <p data-luu-ho-so-status role="status" aria-live="polite"></p>
        <div class="modal-actions">
            <button class="btn secondary" type="button" data-action="close-modal">Hủy</button>
            <button class="btn" type="submit">Lưu địa chỉ</button>
        </div>
    </form>`;
}
