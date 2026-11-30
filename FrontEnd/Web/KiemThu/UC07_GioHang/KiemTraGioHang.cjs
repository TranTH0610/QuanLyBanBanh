const assert = require('node:assert/strict');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Kiểm tra phần nối bánh thật vào giỏ, sửa/xóa và tách hai tài khoản trên cùng trình duyệt. */
async function chay() {
    const { chromium } = layPlaywright();
    const cacMa = JSON.parse(process.env.LOVISONG_KIEM_THU_CAC_BANH || '{}');
    const diaChiApi = process.env.LOVISONG_API_URL;
    const tenKhach = process.env.LOVISONG_KHACH_THU;
    const matKhau = process.env.LOVISONG_MAT_KHAU_THU;
    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHopDat = 0;
    try {
        trinhDuyet = await chromium.launch({
            executablePath: process.env.LOVISONG_BROWSER
                || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
            headless: true
        });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1000 } });
        const loiJavaScript = [];
        trang.on('pageerror', loi => loiJavaScript.push(loi.name));
        await trang.addInitScript(api => {
            const theoDoi = new MutationObserver(() => {
                const meta = document.querySelector('meta[name="dia-chi-api"]');
                if (meta) {
                    meta.content = api;
                    theoDoi.disconnect();
                }
            });
            theoDoi.observe(document, { childList: true, subtree: true });
        }, diaChiApi);

        /** Chuyển hash giữ nguyên phiên trong bộ nhớ, không tải lại cả ứng dụng. */
        async function moTrang(hash) {
            await trang.evaluate(giaTri => { location.hash = giaTri; }, hash);
            await trang.waitForURL('**/#' + hash);
        }

        /** Đăng nhập qua form dùng chung và chờ trở lại giỏ thực. */
        async function dangNhap(hauTo) {
            await trang.locator('[name="username"]').fill(tenKhach + hauTo);
            await trang.locator('[name="password"]').fill(matKhau);
            await trang.locator('[data-form="login"] button[type="submit"]').click();
            await trang.waitForURL('**/#cart');
            await trang.locator('[data-noi-dung-gio] .empty, [data-muc-gio]').first().waitFor();
        }

        /** Chờ hiển thị bộ đếm, không kết luận dựa riêng vào phản hồi HTTP. */
        async function doiSoLuong(soLuong) {
            await trang.waitForFunction(so => document.querySelector('[data-so-luong-gio]')?.textContent === String(so), soLuong);
        }

        await trang.goto('http://127.0.0.1:4173/Web/#cart');
        await trang.getByRole('heading', { name: 'Đăng nhập để xem giỏ bánh' }).waitFor();
        assert.equal(await trang.locator('[data-muc-gio]').count(), 0);
        soTruongHopDat++;

        await moTrang('product/' + cacMa.conHang);
        await trang.locator('[data-nut-dat-banh]').click();
        await trang.waitForURL('**/#login?next=cart');
        await dangNhap('a');
        await trang.getByRole('heading', { name: 'Giỏ bánh đang trống' }).waitFor();
        soTruongHopDat++;

        await moTrang('product/' + cacMa.conHang);
        await trang.locator('[name="soLuong"]').fill('2');
        await trang.locator('[data-nut-dat-banh]').click();
        await doiSoLuong(2);
        assert.match(await trang.locator('#toast').innerText(), /Đã thêm bánh/);
        soTruongHopDat++;

        await moTrang('cart');
        const muc = trang.locator(`[data-muc-gio="${cacMa.conHang}"]`);
        await muc.waitFor();
        assert.equal(await muc.locator('[name="soLuong"]').inputValue(), '2');
        assert.match(await muc.locator('h3').innerText(), /Bánh <img src=x/);
        assert.match(await trang.locator('.summary .total').innerText(), /790[.,]247/);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        assert.equal(await trang.locator('.summary button').isDisabled(), true);
        assert.equal(await trang.locator('.gio-hang-that a[href="#checkout"]').count(), 0);
        soTruongHopDat++;

        for (const width of [375, 768, 1440]) {
            await trang.setViewportSize({ width, height: 950 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true,
                'Giỏ không được tràn ngang ở ' + width);
            soTruongHopDat++;
        }

        await muc.locator('[name="soLuong"]').fill('3');
        await muc.locator('button[type="submit"], form button').click();
        await doiSoLuong(3);
        assert.match(await trang.locator('.summary .total').innerText(), /1[.,]185[.,]370/);
        soTruongHopDat++;

        // Mô phỏng tồn đổi sau khi trang đã tải: bỏ giới hạn HTML, BackEnd vẫn phải từ chối.
        await muc.locator('[name="soLuong"]').evaluate(o => { o.max = '20'; });
        await muc.locator('[name="soLuong"]').fill('6');
        await muc.locator('form button').click();
        await muc.locator('[data-form-error]').waitFor();
        assert.equal(await muc.locator('[name="soLuong"]').inputValue(), '6');
        assert.equal(await trang.locator('[data-so-luong-gio]').textContent(), '3');
        soTruongHopDat++;

        await muc.locator('[data-action="xoa-banh-that"]').click();
        await trang.getByRole('button', { name: 'Quay lại', exact: true }).click();
        assert.equal(await muc.count(), 1);
        assert.equal(await trang.locator('[data-so-luong-gio]').textContent(), '3');
        soTruongHopDat++;

        await trang.locator('[data-action="customer-logout"]').click();
        await moTrang('cart');
        await trang.getByRole('heading', { name: 'Đăng nhập để xem giỏ bánh' }).waitFor();
        await doiSoLuong(0);
        assert.equal(await trang.locator('[data-so-luong-gio]').isVisible(), false);
        await trang.locator('[data-noi-dung-gio] a[href="#login?next=cart"]').click();
        await dangNhap('b');
        await trang.getByRole('heading', { name: 'Giỏ bánh đang trống' }).waitFor();
        assert.equal(await trang.locator('[data-muc-gio]').count(), 0);
        soTruongHopDat++;

        await trang.locator('[data-action="customer-logout"]').click();
        await moTrang('login?next=cart');
        await dangNhap('a');
        await muc.waitFor();
        await doiSoLuong(3);
        assert.equal(await muc.locator('[name="soLuong"]').inputValue(), '3');
        soTruongHopDat++;

        await muc.locator('[data-action="xoa-banh-that"]').click();
        await trang.getByRole('button', { name: 'Xóa bánh', exact: true }).click();
        await trang.getByRole('heading', { name: 'Giỏ bánh đang trống' }).waitFor();
        await doiSoLuong(0);
        soTruongHopDat++;

        await moTrang('menu');
        await trang.locator(`[data-ma-banh="${cacMa.anhHong}"] [data-action="them-banh-that"]`).click();
        await doiSoLuong(1);
        await moTrang('cart');
        await trang.locator(`[data-muc-gio="${cacMa.anhHong}"] .anh-banh-chua-co`).waitFor();
        soTruongHopDat++;

        // Kiểm tra đúng UC-03 bị ảnh hưởng bởi việc dùng chung HTTP, không chạy lại toàn bộ bộ hồ sơ.
        await moTrang('profile');
        await trang.locator('[data-form="profile"]').waitFor();
        assert.match(await trang.locator('[name="name"], [name="hoTen"]').first().inputValue(), /Khách thử giỏ a/);
        soTruongHopDat++;

        // Phản hồi 401 của phiên cũ không được xóa phiên vừa thay; kiểm tra HTTP chung vừa tách.
        assert.equal(await trang.evaluate(async () => {
            const phien = await import('/Web/DungChung/UC01_DangNhap/PhienDangNhap.js');
            const { layGioHang } = await import('/Web/ApiClients/KhachHang/UC07_GioHang/KhachGioHang.js');
            const phienGoc = phien.layPhienDangNhap();
            const fetchGoc = window.fetch;
            let traLoi;
            window.fetch = () => new Promise(hoanThanh => { traLoi = hoanThanh; });
            try {
                const cho = layGioHang().catch(() => null);
                phien.nhanPhienDangNhap({ ...phienGoc, maTruyCap: 'phien-moi-kiem-thu' });
                traLoi(new Response('{}', { status: 401 }));
                await cho;
                return phien.layPhienDangNhap()?.maTruyCap === 'phien-moi-kiem-thu';
            } finally {
                window.fetch = fetchGoc;
                phien.nhanPhienDangNhap(phienGoc);
            }
        }), true);
        soTruongHopDat++;

        const duongDanGio = '**/api/khach-hang/gio-hang';
        await trang.route(duongDanGio, xuLy => xuLy.fulfill({ status: 503,
            contentType: 'application/problem+json', body: JSON.stringify({ title: 'Lỗi giỏ thử' }) }));
        await moTrang('cart');
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).waitFor();
        assert.match(await trang.locator('[data-noi-dung-gio]').innerText(), /Lỗi giỏ thử/);
        await trang.unroute(duongDanGio);
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).click();
        await trang.locator('[data-muc-gio]').waitFor();
        soTruongHopDat++;

        await trang.route(duongDanGio, xuLy => xuLy.fulfill({ status: 401,
            contentType: 'application/json', body: '{}' }));
        await moTrang('menu');
        await moTrang('cart');
        await trang.waitForURL('**/#login');
        await doiSoLuong(0);
        assert.equal(await trang.locator('[data-muc-gio]').count(), 0);
        soTruongHopDat++;

        assert.deepEqual(loiJavaScript, []);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        console.log(`ĐẠT: ${soTruongHopDat} trường hợp Web bánh thật/giỏ hàng.`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error(loi.message);
    process.exitCode = 1;
});
