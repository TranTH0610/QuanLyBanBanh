const cacTrang = {
    KHACH_HANG: new URL('../../KhachHang/TrangKhachHang.html', import.meta.url),
    NHAN_VIEN: new URL('../../NhanVien/TrangNhanVien.html', import.meta.url),
    GIAO_HANG: new URL('../../NguoiGiaoHang/TrangGiaoHang.html', import.meta.url)
};

/** Mỗi tài liệu HTML thuộc một tác nhân; thông tin này không thay thế quyền trong JWT. */
export function layVaiTroCuaTrang() {
    const vaiTro = document.body.dataset.tacNhan;
    return Object.hasOwn(cacTrang, vaiTro) ? vaiTro : 'KHACH_HANG';
}

/** Lấy URL trang riêng của tác nhân, không truyền phiên qua URL hoặc bộ nhớ dùng chung. */
export function layTrangTheoVaiTro(vaiTro) {
    return cacTrang[vaiTro]?.href || cacTrang.KHACH_HANG.href;
}

/** Chọn màn hình đầu tiên của từng trang. */
export function layManHinhMacDinh(vaiTro = layVaiTroCuaTrang()) {
    if (vaiTro === 'NHAN_VIEN') {
        return 'staff/orders';
    }
    if (vaiTro === 'GIAO_HANG') {
        return 'driver';
    }
    return 'home';
}

/** Chuyển liên kết cũ/sai tác nhân sang tài liệu HTML riêng, mở một phiên trong bộ nhớ mới. */
export function chuanHoaTrangTacNhan(trang, thamSo, phien) {
    const vaiTroHienTai = layVaiTroCuaTrang();
    let vaiTroYeuCau = trang === 'staff' ? 'NHAN_VIEN' : trang === 'driver' ? 'GIAO_HANG' : vaiTroHienTai;
    if (trang === 'login') {
        vaiTroYeuCau = { staff: 'NHAN_VIEN', driver: 'GIAO_HANG' }[thamSo.get('role')] || vaiTroHienTai;
    }

    if (vaiTroYeuCau !== vaiTroHienTai) {
        location.replace(layTrangTheoVaiTro(vaiTroYeuCau) + (location.hash || '#login'));
        return true;
    }

    const trangNoiBo = vaiTroHienTai === 'NHAN_VIEN' ? 'staff' : 'driver';
    if (vaiTroHienTai !== 'KHACH_HANG' && !['login', trangNoiBo].includes(trang)) {
        location.hash = phien?.vaiTro === vaiTroHienTai ? layManHinhMacDinh() : 'login';
        return true;
    }

    return false;
}

/** Sau xác thực, đổi URL sang trang đúng vai trò, giữ phiên hiện tại chỉ trong tài liệu này. */
export function ganTrangSauDangNhap(vaiTro, manHinh) {
    if (!Object.hasOwn(cacTrang, vaiTro)) {
        throw new Error('Vai trò này không sử dụng giao diện Web.');
    }

    document.body.dataset.tacNhan = vaiTro;
    const duongDan = new URL(layTrangTheoVaiTro(vaiTro));
    duongDan.hash = manHinh;
    // Cùng origin, đổi địa chỉ tại chỗ để không phải lưu/truyền token khi tải tài liệu mới.
    history.replaceState(null, '', duongDan);
}
