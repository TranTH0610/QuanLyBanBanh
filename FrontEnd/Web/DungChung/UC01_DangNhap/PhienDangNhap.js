let phienHienTai = null;
let henHetHan;

/** Đọc phiên trong bộ nhớ; tự xóa nếu thời hạn do API cung cấp đã hết. */
export function layPhienDangNhap() {
    if (phienHienTai && Date.parse(phienHienTai.hetHanLuc) <= Date.now()) {
        xoaPhienDangNhap();
    }

    return phienHienTai;
}

/** Nhận phiên từ API; Web chỉ mở giao diện của ba vai trò dùng Web. */
export function nhanPhienDangNhap(phanHoi) {
    if (phanHoi?.vaiTro === 'ADMIN') {
        throw new Error('Tài khoản quản lý sử dụng ứng dụng Windows Forms.');
    }

    const vaiTroHopLe = ['KHACH_HANG', 'NHAN_VIEN', 'GIAO_HANG'];
    const thoiDiemHetHan = Date.parse(phanHoi?.hetHanLuc);

    if (!vaiTroHopLe.includes(phanHoi?.vaiTro)
        || !Number.isInteger(phanHoi.maTaiKhoan)
        || phanHoi.maTaiKhoan <= 0
        || typeof phanHoi.tenDangNhap !== 'string'
        || !phanHoi.tenDangNhap
        || typeof phanHoi.maTruyCap !== 'string'
        || !phanHoi.maTruyCap
        || !Number.isFinite(thoiDiemHetHan)
        || thoiDiemHetHan <= Date.now()) {
        throw new Error('Phiên đăng nhập không hợp lệ. Vui lòng đăng nhập lại.');
    }

    xoaPhienDangNhap();
    phienHienTai = Object.freeze({ ...phanHoi });
    henHetHan = setTimeout(baoHetHanPhien, thoiDiemHetHan - Date.now());
    return phienHienTai;
}

/** Xóa mã truy cập trong bộ nhớ khi người dùng kết thúc phiên tại trình duyệt. */
export function xoaPhienDangNhap() {
    clearTimeout(henHetHan);
    phienHienTai = null;
}

/** Chọn giao diện theo vai trò API trả về; chỉ nhận đường quay lại trong danh sách cho phép. */
export function layDuongDanSauDangNhap(duongDanQuayLai = '') {
    const phien = layPhienDangNhap();

    if (phien?.vaiTro === 'NHAN_VIEN') {
        return 'staff/orders';
    }

    if (phien?.vaiTro === 'GIAO_HANG') {
        return 'driver';
    }

    if (phien?.vaiTro === 'KHACH_HANG') {
        const [trang, truyVan = ''] = duongDanQuayLai.split('?');
        const maDon = new URLSearchParams(truyVan).get('maDon');
        // Chấp nhận cả mã mẫu cũ LVS1024 và mã đơn mới; trang quay lại vẫn thuộc danh sách cố định.
        if (['checkout', 'orders'].includes(trang) && /^LVS[A-Z0-9]{1,27}$/.test(maDon || '')) {
            return trang + '?maDon=' + encodeURIComponent(maDon);
        }

        return ['orders', 'profile', 'checkout', 'cart'].includes(duongDanQuayLai)
            ? duongDanQuayLai
            : 'menu';
    }

    return 'login';
}

/** Báo cho router trở về đăng nhập khi phiên hết hạn trong lúc trang vẫn đang mở. */
function baoHetHanPhien() {
    xoaPhienDangNhap();
    globalThis.window?.dispatchEvent(new Event('lvs:het-phien'));
}
