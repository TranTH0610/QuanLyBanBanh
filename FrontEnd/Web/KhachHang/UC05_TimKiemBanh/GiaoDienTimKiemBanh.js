import { esc, icon } from '../../DungChung/components.js';
import { hienThiLuoiBanh, hienThiDanhSachTrong } from '../UC04_XemBanh/GiaoDienXemBanh.js';

/** Hiển thị kết quả đã tìm/lọc tại API; chỉ giữ cách sắp xếp giá hiện có ở trình duyệt. */
export function hienThiDanhSachBanh(duLieu, thamSo) {
    const tuKhoa = thamSo.get('q') || '';
    const maDanhMuc = thamSo.get('category') === 'Tất cả bánh' ? '' : thamSo.get('category') || '';
    const sapXep = ['asc', 'desc'].includes(thamSo.get('sort')) ? thamSo.get('sort') : 'default';
    const cacBanh = duLieu.cacBanh.slice();
    if (sapXep === 'asc') {
        cacBanh.sort((banhA, banhB) => banhA.donGiaHienHanh - banhB.donGiaHienHanh);
    } else if (sapXep === 'desc') {
        cacBanh.sort((banhA, banhB) => banhB.donGiaHienHanh - banhA.donGiaHienHanh);
    }

    const cacDanhMuc = [{ maDanhMuc: '', tenDanhMuc: 'Tất cả bánh' }, ...duLieu.cacDanhMuc];
    return `<form id="catalog-filter" data-form="filter"><div class="filters">
        <div class="search-field">${icon('search')}
            <label class="sr-only" for="search">Tìm bánh theo tên</label>
            <input id="search" type="search" name="q" maxlength="150" placeholder="Bạn đang tìm chiếc bánh nào?" value="${esc(tuKhoa)}">
        </div>
        <input type="hidden" name="category" value="${esc(maDanhMuc)}">
        <label class="sr-only" for="sort">Sắp xếp giá</label>
        <select id="sort" name="sort"><option value="default">Sắp xếp mặc định</option>
            <option value="asc" ${sapXep === 'asc' ? 'selected' : ''}>Giá thấp đến cao</option>
            <option value="desc" ${sapXep === 'desc' ? 'selected' : ''}>Giá cao đến thấp</option></select>
        <button class="btn" type="submit">Tìm bánh</button>
    </div></form>
    <div class="chips" aria-label="Lọc theo danh mục">${cacDanhMuc.map(danhMuc => {
        const duongDan = new URLSearchParams({ category: danhMuc.maDanhMuc, q: tuKhoa, sort: sapXep });
        const daChon = maDanhMuc === String(danhMuc.maDanhMuc);
        return `<a href="#menu?${esc(duongDan.toString())}" class="chip ${daChon ? 'active' : ''}"
            ${daChon ? 'aria-current="true"' : ''}>${esc(danhMuc.tenDanhMuc)}</a>`;
    }).join('')}</div>
    <div class="flex between" style="margin-bottom:24px">
        <p class="muted" role="status" style="font-size:12px">${cacBanh.length} chiếc bánh phù hợp</p>
        <span class="pill">Thanh toán tiền mặt COD</span></div>
    ${cacBanh.length ? hienThiLuoiBanh(cacBanh) : hienThiDanhSachTrong(Boolean(tuKhoa.trim() || maDanhMuc))}`;
}
