const assert = require('node:assert/strict');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

const cacTrang = {
    khach: '/Web/KhachHang/TrangKhachHang.html',
    nhanVien: '/Web/NhanVien/TrangNhanVien.html',
    giaoHang: '/Web/NguoiGiaoHang/TrangGiaoHang.html'
};

/** Chỉ kiểm tra trang/phiên của ba tác nhân; dùng tài khoản mẫu đã nhập và không sửa dữ liệu. */
async function chay() {
    assert.ok(process.env.LOVISONG_MAT_KHAU_MAU, 'Cần cung cấp mật khẩu mẫu qua môi trường.');
    const preview = await moPreview();
    const { chromium } = layPlaywright();
    let trinhDuyet;
    let soTruongHop = 0;
    try {
        trinhDuyet = await chromium.launch({ executablePath: process.env.LOVISONG_BROWSER
            || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true });
        // Cùng một browser context để xác minh các tab không dùng chung phiên đăng nhập.
        const boiCanh = await trinhDuyet.newContext({ viewport: { width: 1440, height: 1000 } });
        if (process.env.LOVISONG_API_URL) {
            await boiCanh.addInitScript(api => {
                const theoDoi = new MutationObserver(() => {
                    const meta = document.querySelector('meta[name="dia-chi-api"]');
                    if (meta) {
                        meta.content = api;
                        theoDoi.disconnect();
                    }
                });
                theoDoi.observe(document, { childList: true, subtree: true });
            }, process.env.LOVISONG_API_URL);
        }
        const cacLoiJs = [];
        boiCanh.on('page', trang => {
            trang.setDefaultTimeout(12000);
            trang.on('pageerror', loi => cacLoiJs.push(loi.name));
        });
        const khach = await boiCanh.newPage();
        const nhanVien = await boiCanh.newPage();
        const giaoHang = await boiCanh.newPage();

        /** Mở URL trang riêng, không truyền token hoặc thông tin tài khoản qua URL. */
        async function mo(trang, tacNhan, manHinh = '') {
            await trang.goto('http://127.0.0.1:4173' + cacTrang[tacNhan] + '#' + manHinh);
        }

        /** Gửi cùng form/API đăng nhập cho mọi tác nhân. */
        async function dangNhap(trang, tenDangNhap, matKhau = process.env.LOVISONG_MAT_KHAU_MAU) {
            await trang.locator('[name="username"]').fill(tenDangNhap);
            await trang.locator('[name="password"]').fill(matKhau);
            await trang.locator('[data-form="login"] button[type="submit"]').click();
        }

        await mo(khach, 'khach', 'login');
        await mo(nhanVien, 'nhanVien');
        await mo(giaoHang, 'giaoHang');
        for (const trang of [khach, nhanVien, giaoHang]) {
            await trang.locator('[data-form="login"]').waitFor();
        }
        assert.equal(await nhanVien.locator('.nav-links').count(), 0);
        assert.equal(await giaoHang.locator('.nav-links').count(), 0);
        assert.equal(await nhanVien.getByRole('link', { name: 'Tạo tài khoản', exact: true }).count(), 0);
        soTruongHop++;

        await dangNhap(nhanVien, 'nhanvien01');
        await nhanVien.locator('.workspace').waitFor();
        assert.ok(nhanVien.url().includes(cacTrang.nhanVien + '#staff/orders'));
        assert.equal(await khach.locator('[data-form="login"]').count(), 1);
        assert.equal(await giaoHang.locator('[data-form="login"]').count(), 1);
        soTruongHop++;

        await dangNhap(giaoHang, 'giaohang01');
        await giaoHang.locator('.delivery-layout').waitFor();
        assert.ok(giaoHang.url().includes(cacTrang.giaoHang + '#driver'));
        assert.equal(await khach.locator('[data-form="login"]').count(), 1);
        assert.equal(await nhanVien.locator('.workspace').count(), 1);
        soTruongHop++;

        await dangNhap(khach, 'khachhang01');
        await khach.locator('.account-link').filter({ hasText: 'khachhang01' }).waitFor();
        assert.ok(khach.url().includes(cacTrang.khach));
        assert.match(await nhanVien.locator('.workspace-top').innerText(), /nhanvien01/);
        assert.match(await giaoHang.locator('.delivery-title').innerText(), /giaohang01/);
        soTruongHop++;

        await khach.locator('a.brand').first().click();
        await khach.locator('.account-link').filter({ hasText: 'khachhang01' }).waitFor();
        await nhanVien.locator('a.brand').first().click();
        await nhanVien.locator('.workspace').waitFor();
        assert.ok(nhanVien.url().includes('#staff/orders'));
        soTruongHop++;

        await nhanVien.locator('[data-action="customer-logout"]').click();
        await nhanVien.locator('[data-form="login"]').waitFor();
        assert.ok(nhanVien.url().includes(cacTrang.nhanVien));
        assert.equal(await giaoHang.locator('.delivery-layout').count(), 1);
        assert.match(await khach.locator('.account-link').innerText(), /khachhang01/);
        soTruongHop++;

        const tabMoi = await boiCanh.newPage();
        await mo(tabMoi, 'giaoHang');
        await tabMoi.locator('[data-form="login"]').waitFor();
        assert.equal(await giaoHang.locator('.delivery-layout').count(), 1);
        await tabMoi.close();
        soTruongHop++;

        await giaoHang.reload();
        await giaoHang.locator('[data-form="login"]').waitFor();
        assert.match(await khach.locator('.account-link').innerText(), /khachhang01/);
        soTruongHop++;

        // Dù mở form từ trang khách, vai trò API vẫn quyết định trang sau đăng nhập.
        const chung = await boiCanh.newPage();
        await mo(chung, 'khach', 'login');
        await dangNhap(chung, 'nhanvien01');
        await chung.locator('.workspace').waitFor();
        assert.ok(chung.url().includes(cacTrang.nhanVien + '#staff/orders'));
        assert.equal(await chung.locator('.nav-links').count(), 0);
        await chung.getByRole('link', { name: 'Khách hàng', exact: true }).click();
        await chung.locator('.account-link').filter({ hasText: 'Đăng nhập' }).waitFor();
        assert.ok(chung.url().includes(cacTrang.khach));
        assert.equal(await chung.locator('[data-action="customer-logout"]').count(), 0);
        assert.match(await khach.locator('.account-link').innerText(), /khachhang01/);
        soTruongHop++;

        await dangNhap(nhanVien, 'nhanvien01', 'mat-khau-sai');
        await nhanVien.locator('[data-form-error]').waitFor();
        assert.equal(await nhanVien.locator('.workspace').count(), 0);
        assert.equal(await giaoHang.locator('[data-form="login"]').count(), 1);
        soTruongHop++;

        await chung.goto('http://127.0.0.1:4173/Web/#staff/orders');
        await chung.locator('[data-form="login"]').waitFor();
        assert.ok(chung.url().includes(cacTrang.nhanVien));
        soTruongHop++;

        const phienTrongBoNho = await khach.evaluate(async () => {
            const { layPhienDangNhap } = await import('/Web/DungChung/UC01_DangNhap/PhienDangNhap.js');
            const phien = layPhienDangNhap();
            return phien?.vaiTro === 'KHACH_HANG'
                && !Object.values(localStorage).some(giaTri => giaTri.includes(phien.maTruyCap))
                && !Object.values(sessionStorage).some(giaTri => giaTri.includes(phien.maTruyCap));
        });
        assert.equal(phienTrongBoNho, true);
        assert.deepEqual(cacLoiJs, []);
        soTruongHop++;
        console.log('ĐẠT: ' + soTruongHop + ' trường hợp trang riêng/phiên độc lập của ba tác nhân.');
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT: ' + loi.message);
    process.exitCode = 1;
});
