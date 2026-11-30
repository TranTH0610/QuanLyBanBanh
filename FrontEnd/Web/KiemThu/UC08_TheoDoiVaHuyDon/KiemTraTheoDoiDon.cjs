const assert = require('node:assert/strict');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Kiểm tra riêng danh sách/chi tiết/hủy đơn thật và lỗi giao diện UC-08. */
async function chay() {
    const { chromium } = layPlaywright();
    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHop = 0;
    try {
        trinhDuyet = await chromium.launch({ executablePath: process.env.LOVISONG_BROWSER
            || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1000 } });
        trang.setDefaultTimeout(12000);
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
        const maDon = process.env.LOVISONG_MA_DON;

        /** Điều hướng SPA giữ phiên hiện tại trong bộ nhớ. */
        async function mo(hash) {
            await trang.evaluate(giaTri => { location.hash = giaTri; }, hash);
            await trang.waitForURL('**/#' + hash);
        }

        /** Đăng nhập tài khoản thử do BackEnd chuẩn bị. */
        async function dangNhap(hauTo) {
            await trang.locator('[name="username"]').fill(process.env.LOVISONG_KHACH_THU + hauTo);
            await trang.locator('[name="password"]').fill(process.env.LOVISONG_MAT_KHAU_THU);
            await trang.locator('[data-form="login"] button[type="submit"]').click();
            await trang.locator('[data-action="customer-logout"]').waitFor();
        }

        await trang.goto('http://127.0.0.1:4173/Web/#orders');
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('[data-don-hang]').count(), 0);
        await dangNhap('b');
        await trang.getByRole('heading', { name: 'Chưa có đơn phù hợp' }).waitFor();
        soTruongHop++;

        await trang.locator('[data-action="customer-logout"]').click();
        await mo('orders');
        await dangNhap('a');
        await trang.locator('[data-don-hang]').waitFor();
        assert.equal(await trang.locator('[data-don-hang]').count(), 1);
        assert.match(await trang.locator('[data-don-hang]').innerText(), new RegExp(maDon));
        soTruongHop++;

        await trang.getByRole('link', { name: 'Xem chi tiết', exact: true }).click();
        const chiTiet = trang.locator('[data-chi-tiet-don]');
        await chiTiet.waitFor();
        assert.match(await chiTiet.innerText(), /Người nhận <b>thử<\/b>/);
        assert.match(await chiTiet.innerText(), /Địa chỉ snapshot/);
        assert.match(await chiTiet.innerText(), /Lịch sử xử lý/);
        assert.match(await chiTiet.innerText(), /25[.,]000/);
        assert.equal(await chiTiet.locator('img, script').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHop++;

        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 1000 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true,
                'Chi tiết không được tràn chiều ngang tại ' + chieuRong);
        }
        await trang.screenshot({ path: 'BackEnd/KiemThu/UC08_TheoDoiVaHuyDon/obj/DoiChieu/Web-ChiTietDon.png', fullPage: true });
        soTruongHop++;

        let soHuy = 0;
        trang.on('request', yeuCau => {
            if (yeuCau.method() === 'POST' && yeuCau.url().endsWith('/huy')) {
                soHuy++;
            }
        });
        await trang.locator('[data-action="hoi-huy-don"]').click();
        await trang.locator('#modal [data-action="close-modal"]').last().click();
        assert.equal(soHuy, 0);
        soTruongHop++;

        // Lỗi tải cho phép thử lại và không đưa dữ liệu mẫu vào thay thế.
        await trang.route('**/api/khach-hang/don-hang/' + maDon, async tuyen => {
            await tuyen.fulfill({ status: 503, contentType: 'application/problem+json', body: JSON.stringify({ title: 'Lỗi tải thử' }) });
        }, { times: 1 });
        await trang.locator('[data-action="tai-lai-don"]').click();
        await trang.getByRole('alert').filter({ hasText: 'Lỗi tải thử' }).waitFor();
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).click();
        await chiTiet.waitFor();
        soTruongHop++;

        await trang.reload();
        await trang.locator('[data-form="login"]').waitFor();
        await dangNhap('a');
        await chiTiet.waitFor();
        assert.match(trang.url(), new RegExp('orders\\?maDon=' + maDon));
        soTruongHop++;

        // Giả lập trạng thái đổi phía máy chủ: Web phải tải lại sau 409, không tự gửi hủy lần nữa.
        await trang.route('**/api/khach-hang/don-hang/' + maDon + '/huy', async tuyen => {
            await tuyen.fulfill({ status: 409, contentType: 'application/problem+json', body: JSON.stringify({ title: 'Đơn vừa được xử lý' }) });
        }, { times: 1 });
        await trang.locator('[data-action="hoi-huy-don"]').click();
        await trang.getByRole('button', { name: 'Xác nhận hủy đơn', exact: true }).click();
        await chiTiet.waitFor();
        assert.equal(soHuy, 1);
        soTruongHop++;

        // Giữ phản hồi sau commit để kiểm tra khóa gửi lặp trong lúc đang chờ.
        let daCommit;
        const doiCommit = new Promise(resolve => { daCommit = resolve; });
        let moPhanHoi;
        const choPhanHoi = new Promise(resolve => { moPhanHoi = resolve; });
        await trang.route('**/api/khach-hang/don-hang/' + maDon + '/huy', async tuyen => {
            const phanHoi = await tuyen.fetch();
            daCommit();
            await choPhanHoi;
            await tuyen.fulfill({ response: phanHoi });
        }, { times: 1 });
        await trang.locator('[data-action="hoi-huy-don"]').click();
        await trang.locator('[name="lyDo"]').fill('Đổi kế hoạch <script>window.maDoc=1</script>');
        await trang.getByRole('button', { name: 'Xác nhận hủy đơn', exact: true }).click();
        await doiCommit;
        assert.equal(await trang.getByRole('button', { name: 'Xác nhận hủy đơn', exact: true }).isDisabled(), true);
        await trang.locator('[data-form="huy-don-that"]').evaluate(form => form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })));
        assert.equal(soHuy, 2);
        moPhanHoi();
        await trang.waitForFunction(() => document.querySelector('[data-chi-tiet-don]')?.innerText.includes('Đổi kế hoạch'));
        assert.equal(await trang.locator('[data-action="hoi-huy-don"]').count(), 0);
        assert.equal(await chiTiet.locator('.history-row').count(), 2);
        assert.equal(await chiTiet.locator('script').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHop++;

        await mo('orders?status=CHO_XAC_NHAN');
        await trang.getByRole('heading', { name: 'Chưa có đơn phù hợp' }).waitFor();
        await mo('orders?status=DA_HUY');
        await trang.locator('[data-don-hang]').waitFor();
        assert.equal(await trang.locator('[data-don-hang]').count(), 1);
        soTruongHop++;

        await trang.locator('[data-action="customer-logout"]').click();
        await mo('orders?maDon=' + maDon);
        await dangNhap('b');
        await trang.getByRole('alert').filter({ hasText: 'Không tìm thấy đơn hàng của bạn' }).waitFor();
        assert.equal(await trang.locator('[data-chi-tiet-don]').count(), 0);
        assert.deepEqual(loiJs, []);
        soTruongHop++;
        console.log('ĐẠT: ' + soTruongHop + ' trường hợp Web UC-08.');
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT Web UC-08: ' + loi.message);
    process.exitCode = 1;
});
