import { esc, table } from '../../DungChung/components.js';
import { workspace, pageTitle } from '../../NoiBoDungChung/operations.js';

/** Màn hình tồn chỉ đọc; số liệu không được dùng khi API chưa kiểm chứng được. */
export function hienThiKhungTon() {
    return workspace(`${pageTitle('Bánh sẵn sàng trong bếp', 'Đối chiếu số lượng hiện có, đang giữ và còn khả dụng.')}
        <section class="panel" id="trang-ton-15">
            <form id="tra-cuu-ton-15" class="filters">
                <div class="form-field"><label for="ten-banh-15">Tên bánh</label>
                    <input id="ten-banh-15" name="tuKhoa" maxlength="150" placeholder="Tìm bánh theo tên"></div>
                <div class="form-field"><label for="ma-banh-15">Mã bánh</label>
                    <input id="ma-banh-15" name="maBanh" type="number" min="1" max="2147483647" step="1" placeholder="Tất cả"></div>
                <div class="form-field"><label for="danh-muc-ton-15">Danh mục</label>
                    <select id="danh-muc-ton-15" name="maDanhMuc"><option value="">Tất cả danh mục</option></select></div>
                <button type="submit" class="btn secondary">Tra cứu</button>
            </form>
            <p id="thong-bao-ton-15" role="status" aria-live="polite" style="margin:20px 0">Đang tải tồn bánh…</p>
            <div id="danh-sach-ton-15"></div>
            <p class="screen-note">Khả dụng = hiện có − đang giữ. Nhân viên không có quyền điều chỉnh tồn.</p>
        </section>`, 'stock');
}

/** Không đổi dữ liệu thiếu thành số 0; cảnh báo bánh ngừng bán hoặc chưa có tồn. */
export function hienThiTon(cacBanh, cacDanhMuc) {
    const tenDanhMuc = new Map(cacDanhMuc.map(danhMuc => [danhMuc.maDanhMuc, danhMuc.tenDanhMuc]));
    return table(['Bánh', 'Hiện có', 'Đang giữ', 'Khả dụng', 'Tình trạng'], cacBanh.map(banh => `<tr>
        <td>${esc(banh.tenBanh)}<small class="muted" style="display:block">#${esc(banh.maBanh)} · ${esc(tenDanhMuc.get(banh.maDanhMuc) || 'Danh mục đã ngừng')}</small></td>
        <td>${esc(banh.soLuongHienCo ?? 'Chưa xác định')}</td><td>${esc(banh.soLuongDangGiu ?? 'Chưa xác định')}</td>
        <td><b>${esc(banh.soLuongKhaDung ?? 'Chưa xác định')}</b></td>
        <td><span class="pill ${banh.canhBao ? 'gray' : 'green'}">${esc(banh.canhBao || 'Còn bánh')}</span></td>
    </tr>`));
}
