import { hienThiAnhBanh } from '../../DungChung/HienThiAnhBanh.js';
export { ganXuLyAnhBanh } from '../../DungChung/HienThiAnhBanh.js';
import { esc, icon } from '../../DungChung/components.js';
import { money, image } from '../../DungChung/store.js';

/** Dựng trang chủ, giữ hình thương hiệu và chờ danh mục/bánh thật từ API. */
export function hienThiTrangChu() {
    return `<div class="container">
        <section class="hero" aria-labelledby="hero-title">
            <div class="hero-copy">
                <p class="eyebrow">Bánh xinh · Gửi chút thương</p>
                <h1 id="hero-title">Một chút ngọt ngào,<br>một ngày <em>thật xinh.</em></h1>
                <p>Những chiếc bánh mềm thơm, những niềm vui bé nhỏ.<br>Để Lò gửi một chút ngọt ngào đến bạn hôm nay.</p>
                <a class="btn" href="#menu">Khám phá menu ${icon('arrow')}</a>
            </div>
            <div class="hero-media">
                <img class="hero-photo" src="${image('strawberry')}" alt="Bánh kem dâu tây minh họa của Lò"
                     width="480" height="480" fetchpriority="high">
                <span class="spark s1" aria-hidden="true">✧</span><span class="spark s2" aria-hidden="true">✧</span>
                <div class="hero-stamp" aria-hidden="true">một chút<b>ngọt ngào</b>từ Lò Vi Sóng</div>
                <span class="hero-note">SWEET LITTLE MOMENTS</span>
            </div>
        </section>
        <div class="trust-strip">
            <div class="trust-item">${icon('cake')}<div><b>Bánh thành phẩm sẵn có</b>
                <small>Chọn bánh theo số lượng khả dụng</small></div></div>
            <div class="trust-item">${icon('truck')}<div><b>Gửi bánh đến tận nơi</b>
                <small>Đóng gói cẩn thận, trao tay nhẹ nhàng</small></div></div>
            <div class="trust-item">${icon('wallet')}<div><b>Thanh toán khi nhận bánh</b>
                <small>An tâm với hình thức tiền mặt COD</small></div></div>
        </div>
        <section class="section" data-danh-muc-trang-chu></section>
        <section class="section">
            <div class="section-head"><div><p class="eyebrow">Từ căn bếp Lò Vi Sóng</p>
                <h2>Những chiếc bánh thương</h2></div>
                <a href="#menu" class="text-link">Xem menu ${icon('chevron')}</a></div>
            <div data-noi-dung-banh>${hienThiDangTai()}</div>
        </section>
        <section class="story-banner">
            <img src="${image('croissant')}" alt="Ảnh minh họa bánh croissant thơm bơ" width="600" height="300" loading="lazy">
            <div class="story-copy"><p class="eyebrow">Lò và những điều bé nhỏ</p>
                <h2>Không cần dịp đặc biệt<br>để có một ngày ngọt ngào.</h2>
                <p>Một chiếc bánh cho mình, một hộp nhỏ gửi người thương. Đôi khi, niềm vui chỉ đơn giản như thế.</p>
                <a class="text-link" href="#menu">Ghé menu bánh ${icon('arrow')}</a>
            </div>
        </section>
    </div>`;
}

/** Dựng khung menu hoặc chi tiết, không hiển thị tạm bánh mẫu trong lúc tải. */
export function hienThiKhungXemBanh(laChiTiet = false) {
    const tieuDe = laChiTiet ? '' : `<div class="page-heading">
        <div class="breadcrumb"><a href="#home">Trang chủ</a> / Menu bánh</div>
        <p class="eyebrow">Có một chiếc bánh dành cho bạn</p><h1>Menu bánh Lò Vi Sóng</h1>
        <p class="muted">Chọn chút ngọt ngào bạn đang tìm kiếm.</p></div>`;
    return `<div class="container">${tieuDe}<div data-noi-dung-banh>${hienThiDangTai()}</div></div>`;
}

/** Hiển thị trạng thái tải truy cập được bằng trình đọc màn hình. */
export function hienThiDangTai() {
    return '<p class="panel" role="status" aria-live="polite">Đang tải thông tin bánh…</p>';
}

/** Giữ trạng thái trống riêng với lỗi tải để không tạo cảm giác dữ liệu mẫu là dữ liệu thật. */
export function hienThiDanhSachTrong(daLoc = false) {
    return `<section class="empty">
        <span class="empty-illustration" aria-hidden="true">${icon('cake')}</span>
        <h2>${daLoc ? 'Chưa tìm thấy chiếc bánh này' : 'Lò chưa có bánh để hiển thị'}</h2>
        <p class="muted">${daLoc ? 'Thử tên khác hoặc xem tất cả bánh nhé.' : 'Bạn ghé lại sau để xem những chiếc bánh mới nhé.'}</p>
        ${daLoc ? '<a class="btn" href="#menu">Xem tất cả bánh</a>' : ''}
    </section>`;
}

/** Dùng một kiểu thẻ bánh cho trang chủ, menu và gợi ý ở chi tiết. */
export function hienThiLuoiBanh(cacBanh) {
    return `<div class="product-grid">${cacBanh.map(hienThiTheBanh).join('')}</div>`;
}

/** Hiển thị thẻ bánh thật và nút thêm vào giỏ khi còn khả dụng. */
function hienThiTheBanh(banh) {
    return `<article class="product-card" data-ma-banh="${Number(banh.maBanh)}">
        <div class="product-visual"><a href="#product/${Number(banh.maBanh)}" aria-label="Xem ${esc(banh.tenBanh)}">
            ${hienThiAnhBanh(banh)}</a>
            <span class="product-badge">${banh.coTheDat ? 'Bánh Lò Vi Sóng' : 'Hết hàng'}</span>
        </div>
        <div class="product-info"><p class="product-category">${esc(banh.tenDanhMuc)}</p>
            <h3><a href="#product/${Number(banh.maBanh)}">${esc(banh.tenBanh)}</a></h3>
            <div class="flex between"><div><span class="price">${money(banh.donGiaHienHanh)}</span>
                <p class="product-meta">${banh.coTheDat ? 'Còn ' + banh.soLuongKhaDung + ' bánh' : 'Hẹn bạn mẻ bánh sau'}</p></div>
                <button class="add-button" data-action="them-banh-that" data-id="${Number(banh.maBanh)}"
                    aria-label="Thêm ${esc(banh.tenBanh)} vào giỏ" ${banh.coTheDat ? '' : 'disabled'}>
                    ${icon('plus')}</button>
            </div>
        </div>
    </article>`;
}

/** Hiển thị thông tin chi tiết và tình trạng đặt mua; thao tác giỏ thuộc UC-07. */
export function hienThiChiTietBanh(banh) {
    return `<div class="page-heading"><div class="breadcrumb">
        <a href="#home">Trang chủ</a> / <a href="#menu">Menu bánh</a> / ${esc(banh.tenBanh)}</div></div>
    <section class="two-column product-detail-grid">
        ${hienThiAnhBanh(banh, true)}
        <div class="detail-body" style="padding:20px 12px">
            <p class="eyebrow">${esc(banh.tenDanhMuc)}</p>
            <h1 class="serif" style="margin:15px 0">${esc(banh.tenBanh)}</h1>
            <span class="price">${money(banh.donGiaHienHanh)}</span>
            <p style="white-space:pre-line;overflow-wrap:anywhere">${esc(banh.moTa || 'Mô tả đang được cập nhật.')}</p>
            <span class="pill ${banh.coTheDat ? 'green' : 'gray'}">
                ${banh.coTheDat ? 'Có sẵn ' + banh.soLuongKhaDung + ' bánh' : 'Hiện chưa có bánh khả dụng'}</span>
            <div class="divider"></div>
            <form data-form="them-banh-that" data-id="${Number(banh.maBanh)}" class="bieu-mau-them-banh">
                <label for="so-luong-banh">Số lượng</label>
                <input id="so-luong-banh" name="soLuong" type="number" min="1" step="1"
                    max="${banh.soLuongKhaDung}" value="1" required ${banh.coTheDat ? '' : 'disabled'}>
                <button class="btn" data-nut-dat-banh ${banh.coTheDat ? '' : 'disabled'}>
                    ${icon('bag')} ${banh.coTheDat ? 'Thêm vào giỏ' : 'Hết hàng'}
                </button>
            </form>
            <div class="divider"></div>
            <p class="flex" style="font-size:12px">${icon('truck')} Giao tận nơi · Nhân viên xác nhận trước khi chuẩn bị</p>
            <p class="flex" style="font-size:12px">${icon('wallet')} Chỉ thanh toán tiền mặt khi nhận bánh</p>
        </div>
    </section>
    <section class="section" data-banh-goi-y></section>`;
}

/** Hiển thị danh mục thật trên trang chủ, không lấy tên hoặc số lượng từ dữ liệu mẫu. */
export function hienThiDanhMucTrangChu(cacDanhMuc) {
    if (!cacDanhMuc.length) {
        return '';
    }

    return `<div class="section-head"><div><p class="eyebrow">Một chiếc bánh, một niềm vui</p>
        <h2>Hôm nay bạn thích gì?</h2></div><a href="#menu" class="text-link">Tất cả bánh ${icon('chevron')}</a></div>
        <div class="chips">${cacDanhMuc.map(danhMuc =>
            `<a class="chip" href="#menu?category=${Number(danhMuc.maDanhMuc)}">${esc(danhMuc.tenDanhMuc)}</a>`
        ).join('')}</div>`;
}
