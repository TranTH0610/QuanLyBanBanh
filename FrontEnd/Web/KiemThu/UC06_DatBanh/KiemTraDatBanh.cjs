const assert = require('node:assert/strict');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Chỉ kiểm tra luồng Web đặt thật và các điểm nối giỏ/hồ sơ; không chạy các màn hình vận hành mẫu. */
async function chay() {
    const { chromium } = layPlaywright();
    const cacMa = JSON.parse(process.env.LOVISONG_CAC_BANH || '{}');
    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHop = 0;
    try {
        trinhDuyet = await chromium.launch({ executablePath: process.env.LOVISONG_BROWSER
            || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1000 } });
        const loiJs = [];
        trang.on('pageerror', loi => loiJs.push(loi.name));
        await trang.addInitScript(api => {
            const theoDoi = new MutationObserver(() => {
                const meta = document.querySelector('meta[name="dia-chi-api"]');
                if (meta) {
                    meta.content = api;
                    theoDoi.disconnect();
                }
            });
            theoDoi.observe(document, { childList: true, subtree: true });
        }, process.env.LOVISONG_API_URL);

        /** Chuyển trang trong SPA để giữ phiên trong bộ nhớ. */
        async function mo(hash) {
            await trang.evaluate(giaTri => { location.hash = giaTri; }, hash);
            await trang.waitForURL('**/#' + hash);
        }

        /** Đăng nhập thật bằng khách tạm đã chuẩn bị ở BackEnd. */
        async function dangNhap(hauTo) {
            await trang.locator('[name="username"]').fill(process.env.LOVISONG_KHACH_THU + hauTo);
            await trang.locator('[name="password"]').fill(process.env.LOVISONG_MAT_KHAU_THU);
            await trang.locator('[data-form="login"] button[type="submit"]').click();
            await trang.locator('[data-action="customer-logout"]').waitFor();
        }

        await trang.goto('http://127.0.0.1:4173/Web/#checkout');
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('[data-form="dat-banh"]').count(), 0);
        await dangNhap('a');
        await trang.locator('[data-noi-dung-dat-banh] [role="alert"]').waitFor();
        assert.match(await trang.locator('[data-noi-dung-dat-banh]').innerText(), /Giỏ bánh đang trống/);
        soTruongHop++;

        await mo('product/' + cacMa.conHang);
        await trang.locator('[data-nut-dat-banh]').click();
        await trang.waitForFunction(() => document.querySelector('[data-so-luong-gio]')?.textContent === '1');
        await mo('cart');
        await trang.getByRole('link', { name: 'Tiến hành đặt bánh', exact: true }).click();
        await trang.locator('[data-form="dat-banh"]').waitFor();
        assert.equal(await trang.locator('[name="nguoiNhan"]').inputValue(), 'Khách đặt thử a');
        assert.equal(await trang.locator('[name="diaChiDayDu"]').inputValue(), '');
        assert.match(await trang.locator('[data-tom-tat-dat-banh]').innerText(), /25[.,]000/);
        assert.match(await trang.locator('[data-tom-tat-dat-banh] .total').innerText(), /420[.,]123/);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHop++;

        let soPost = 0;
        const cacBody = [];
        trang.on('request', yc => {
            if (yc.method() === 'POST' && new URL(yc.url()).pathname === '/api/khach-hang/dat-banh') {
                soPost++;
                cacBody.push(yc.postDataJSON());
            }
        });
        await trang.getByRole('button', { name: 'Xác nhận đặt bánh' }).click();
        assert.equal(await trang.locator('[name="diaChiDayDu"]').evaluate(o => o.validity.valueMissing), true);
        assert.equal(soPost, 0);
        soTruongHop++;

        // Chỉ chuẩn bị hai địa chỉ thật cho form UC-06, không kiểm tra lại toàn bộ UC-03.
        await trang.evaluate(async () => {
            const { luuDiaChiGiao } = await import('/Web/ApiClients/KhachHang/UC03_ThongTinCaNhan/KhachThongTinCaNhan.js');
            await luuDiaChiGiao(null, { nguoiNhan: 'Người nhận thứ nhất', soDienThoaiNhan: '0900000000', diaChiDayDu: 'Địa chỉ đã lưu thứ nhất' });
            await luuDiaChiGiao(null, { nguoiNhan: 'Người nhận thứ hai', soDienThoaiNhan: '0900000001', diaChiDayDu: 'Địa chỉ đã lưu thứ hai' });
        });
        await mo('menu');
        await mo('checkout');
        await trang.locator('[data-form="dat-banh"]').waitFor();
        assert.equal(await trang.locator('[name="nguoiNhan"]').inputValue(), 'Người nhận thứ nhất');
        const luaChonThuHai = await trang.locator('[data-chon-dia-chi-dat] option').filter({ hasText: 'Địa chỉ đã lưu thứ hai' }).getAttribute('value');
        await trang.locator('[data-chon-dia-chi-dat]').selectOption(luaChonThuHai);
        assert.equal(await trang.locator('[name="nguoiNhan"]').inputValue(), 'Người nhận thứ hai');
        assert.equal(await trang.locator('[name="diaChiDayDu"]').inputValue(), 'Địa chỉ đã lưu thứ hai');
        soTruongHop++;

        await trang.locator('[data-chon-dia-chi-dat]').selectOption('');
        await trang.locator('[name="nguoiNhan"]').fill('Người nhận Web');
        await trang.locator('[name="diaChiDayDu"]').fill('Địa chỉ nhập riêng cho đơn Web');
        await trang.locator('[name="ghiChu"]').fill('Giữ nguyên hộp <script>window.maDoc=1</script>');
        for (const width of [375, 768, 1440]) {
            await trang.setViewportSize({ width, height: 1000 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true,
                'Đặt bánh không được tràn ngang ở ' + width);
            soTruongHop++;
        }

        const mau = '**/api/khach-hang/dat-banh';
        await trang.route(mau, xuLy => xuLy.fulfill({ status: 409, contentType: 'application/problem+json',
            body: JSON.stringify({ title: 'Giá vừa thay đổi. Vui lòng xem lại.' }) }));
        await trang.getByRole('button', { name: 'Xác nhận đặt bánh' }).click();
        await trang.locator('[data-trang-thai-dat-banh]').filter({ hasText: 'Đã cập nhật giá/giỏ mới' }).waitFor();
        assert.equal(soPost, 1);
        assert.equal(await trang.locator('[name="nguoiNhan"]').inputValue(), 'Người nhận Web');
        assert.equal(await trang.locator('[name="diaChiDayDu"]').inputValue(), 'Địa chỉ nhập riêng cho đơn Web');
        await trang.unroute(mau);
        soTruongHop++;

        let maDonDaTao;
        let tiepTuc;
        let baoDaGui;
        const daGui = new Promise(xong => { baoDaGui = xong; });
        // API đã commit nhưng trình duyệt mất phản hồi; thử lại phải trả đúng đơn cũ.
        await trang.route(mau, async xuLy => {
            baoDaGui();
            await new Promise(xong => { tiepTuc = xong; });
            const phanHoi = await xuLy.fetch();
            assert.equal(phanHoi.status(), 201);
            maDonDaTao = (await phanHoi.json()).maDon;
            await xuLy.abort('failed');
        });
        await trang.getByRole('button', { name: 'Xác nhận đặt bánh' }).click();
        await daGui;
        await trang.locator('[data-form="dat-banh"]').evaluate(form =>
            form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })));
        assert.equal(soPost, 2);
        tiepTuc();
        await trang.locator('[data-form-error]').filter({ hasText: 'Không kết nối' }).waitFor();
        await trang.getByRole('button', { name: 'Xác nhận đặt bánh' }).waitFor({ state: 'visible' });
        await trang.unroute(mau);
        assert.equal(await trang.locator('[name="nguoiNhan"]').inputValue(), 'Người nhận Web');
        soTruongHop++;

        await trang.getByRole('button', { name: 'Xác nhận đặt bánh' }).click();
        await trang.locator('[data-dat-banh-thanh-cong]').waitFor();
        assert.equal(await trang.locator('[data-ma-don]').innerText(), maDonDaTao);
        assert.equal(soPost, 3);
        assert.equal(cacBody[1].maXacNhan, cacBody[2].maXacNhan);
        assert.equal(Object.hasOwn(cacBody[2], 'phiGiaoHang'), false);
        assert.equal(Object.hasOwn(cacBody[2], 'tongCOD'), false);
        assert.match(await trang.locator('[data-dat-banh-thanh-cong]').innerText(), /Chờ xác nhận/);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        await trang.waitForFunction(() => document.querySelector('[data-so-luong-gio]')?.textContent === '0');
        soTruongHop++;

        await mo('menu');
        await mo('checkout?maDon=' + maDonDaTao);
        await trang.locator('[data-dat-banh-thanh-cong]').waitFor();
        assert.match(await trang.locator('[data-dat-banh-thanh-cong]').innerText(), /Người nhận Web/);
        soTruongHop++;

        await trang.reload();
        await trang.locator('[data-form="login"]').waitFor();
        await dangNhap('a');
        await trang.locator('[data-dat-banh-thanh-cong]').waitFor();
        assert.equal(await trang.locator('[data-ma-don]').innerText(), maDonDaTao);
        soTruongHop++;

        await trang.locator('[data-action="customer-logout"]').click();
        await mo('login?next=checkout');
        await dangNhap('b');
        await mo('checkout?maDon=' + maDonDaTao);
        await trang.locator('[data-noi-dung-dat-banh] [role="alert"]').waitFor();
        assert.equal(await trang.locator('[data-dat-banh-thanh-cong]').count(), 0);
        assert.match(await trang.locator('[data-noi-dung-dat-banh]').innerText(), /Không tìm thấy/);
        soTruongHop++;

        assert.deepEqual(loiJs, []);
        console.log(`ĐẠT: ${soTruongHop} trường hợp Web UC-06, gồm mất phản hồi sau commit và thử lại đúng đơn.`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error(loi.message);
    process.exitCode = 1;
});
