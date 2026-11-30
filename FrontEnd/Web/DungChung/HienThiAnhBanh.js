import { esc, icon, webURL } from './components.js';

/** Chỉ dùng URL ảnh HTTP(S); ảnh thiếu hoặc đường dẫn khác giao thức được thay bằng trạng thái rõ ràng. */
export function hienThiAnhBanh(banh, laChiTiet = false) {
    let duongDan = null;
    if (typeof banh.duongDanHinhAnh === 'string' && banh.duongDanHinhAnh.trim()) {
        try {
            const diaChi = new URL(banh.duongDanHinhAnh, webURL);
            if (['http:', 'https:'].includes(diaChi.protocol)) {
                duongDan = diaChi.href;
            }
        } catch {
            // Không đưa đường dẫn ảnh sai định dạng vào giao diện.
        }
    }

    if (!duongDan) {
        return hienThiAnhChuaCo(laChiTiet);
    }

    return `<img data-anh-banh data-anh-chi-tiet="${laChiTiet}" src="${esc(duongDan)}" alt="${esc(banh.tenBanh)}"
        width="${laChiTiet ? 650 : 400}" height="${laChiTiet ? 600 : 380}" loading="${laChiTiet ? 'eager' : 'lazy'}"
        class="${laChiTiet ? 'anh-chi-tiet-banh' : ''}">`;
}

/** Hiển thị ảnh chưa có thay vì dùng ảnh một loại bánh khác. */
function hienThiAnhChuaCo(laChiTiet = false) {
    return `<div class="anh-banh-chua-co ${laChiTiet ? 'anh-chi-tiet-banh' : ''}" role="img" aria-label="Ảnh đang cập nhật">
        ${icon('cake')}<span>Ảnh đang cập nhật</span></div>`;
}

/** Xử lý ảnh hỏng trên các phần vừa dựng mà không dùng thuộc tính onerror trong HTML. */
export function ganXuLyAnhBanh(khung) {
    khung.querySelectorAll('img[data-anh-banh]').forEach(anh => {
        const thayAnhLoi = () => {
            const khungTam = document.createElement('div');
            khungTam.innerHTML = hienThiAnhChuaCo(anh.dataset.anhChiTiet === 'true');
            anh.replaceWith(khungTam.firstElementChild);
        };
        anh.addEventListener('error', thayAnhLoi, { once: true });
        if (anh.complete && anh.naturalWidth === 0) {
            thayAnhLoi();
        }
    });
}

