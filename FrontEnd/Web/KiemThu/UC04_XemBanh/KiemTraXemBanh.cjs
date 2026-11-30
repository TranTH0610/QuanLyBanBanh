const assert = require('node:assert/strict');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Chỉ kiểm tra xem bánh UC-04 ở trạng thái chưa đăng nhập, không thực hiện giỏ hàng hoặc đặt đơn. */
async function chay() {
    const { chromium } = layPlaywright();
    const cacMa = JSON.parse(process.env.LOVISONG_KIEM_THU_CAC_BANH || '{}');
    const tenBanh = process.env.LOVISONG_KIEM_THU_TEN_BANH;
    const tenDanhMuc = process.env.LOVISONG_KIEM_THU_TEN_DANH_MUC;
    const diaChiApi = process.env.LOVISONG_API_URL;
    assert.ok(cacMa.conHang && tenBanh && tenDanhMuc && diaChiApi);
    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHopDat = 0;

    try {
        trinhDuyet = await chromium.launch({
            executablePath: process.env.LOVISONG_BROWSER
                || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
            headless: true
        });
        const trang = await trinhDuyet.newPage({ viewport: { width: 375, height: 812 } });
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

        /** Mở menu và đợi đúng bánh tạm từ API, không chờ theo dữ liệu mẫu cũ. */
        async function moMenu() {
            await trang.goto('http://127.0.0.1:4173/Web/#menu');
            await trang.locator(`[data-ma-banh="${cacMa.conHang}"]`).waitFor();
        }

        /** Mở chi tiết qua URL như khách vãng lai và chờ thông tin API. */
        async function moChiTiet(maBanh, tenMongDoi) {
            await trang.goto('http://127.0.0.1:4173/Web/#product/' + maBanh);
            await trang.locator('.detail-body h1').filter({ hasText: tenMongDoi }).waitFor();
        }

        await moMenu();
        const theConHang = trang.locator(`[data-ma-banh="${cacMa.conHang}"]`);
        assert.equal(await theConHang.locator('h3').innerText(), tenBanh);
        assert.match(await theConHang.innerText(), /Còn 5 bánh/);
        assert.equal(await trang.locator(`[data-ma-banh="${cacMa.tamNgung}"]`).count(), 0);
        assert.equal(await trang.locator(`[data-ma-banh="${cacMa.danhMucNgung}"]`).count(), 0);
        assert.equal(await trang.getByRole('link', { name: tenDanhMuc, exact: true }).count(), 1);
        assert.equal(await trang.locator('[data-action="customer-logout"]').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        assert.equal(await trang.locator('img[src="x"]').count(), 0);
        soTruongHopDat++;

        await theConHang.locator('h3 a').click();
        await trang.waitForURL('**/#product/' + cacMa.conHang);
        await trang.locator('.detail-body h1').filter({ hasText: tenBanh }).waitFor();
        assert.match(await trang.locator('.detail-body').innerText(), /Có sẵn 5 bánh/);
        assert.match(await trang.locator('.detail-body').innerText(), /Mô tả thật <script>/);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        await trang.locator('img.anh-chi-tiet-banh').waitFor();
        await trang.waitForFunction(() => document.querySelector('img.anh-chi-tiet-banh')?.naturalWidth > 0);
        soTruongHopDat++;

        for (const [truongHop, ten] of [
            ['hetLuong', 'Hết số lượng'], ['hetTrangThai', 'Trạng thái hết hàng'], ['chuaCoTon', 'Chưa có tồn']
        ]) {
            await moChiTiet(cacMa[truongHop], ten);
            assert.equal(await trang.locator('[data-nut-dat-banh]').isDisabled(), true);
            assert.match(await trang.locator('.detail-body .pill').innerText(), /chưa có bánh khả dụng/);
            soTruongHopDat++;
        }

        await moChiTiet(cacMa.chuaCoTon, 'Chưa có tồn');
        assert.equal(await trang.getByRole('img', { name: 'Ảnh đang cập nhật', exact: true }).count() > 0, true);
        assert.match(await trang.locator('.detail-body').innerText(), /Mô tả đang được cập nhật/);
        soTruongHopDat++;

        await moChiTiet(cacMa.anhHong, 'Ảnh hỏng');
        await trang.locator('.product-detail-grid > .anh-banh-chua-co').waitFor();
        assert.equal(await trang.locator('.detail-body h1').count(), 1);
        soTruongHopDat++;

        await moChiTiet(cacMa.anhSaiGiaoThuc, 'Ảnh sai giao thức');
        assert.equal(await trang.locator('img[src^="javascript:"]').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHopDat++;

        for (const maBanh of [cacMa.tamNgung, cacMa.danhMucNgung, 2147483647, 'ma_sai']) {
            await trang.goto('http://127.0.0.1:4173/Web/#product/' + maBanh);
            await trang.getByRole('heading', { name: 'Bánh hiện không khả dụng', exact: true }).waitFor();
            assert.equal(await trang.locator('[data-nut-dat-banh]').count(), 0);
            soTruongHopDat++;
        }

        const phanHoiThuc = await fetch(new URL('/api/banh', diaChiApi));
        const danhSachThuc = await phanHoiThuc.json();
        await trang.goto('http://127.0.0.1:4173/Web/#home');
        const cacMaTrangChu = danhSachThuc.cacBanh.slice(0, 4).map(banh => banh.maBanh);
        for (const ma of cacMaTrangChu) {
            await trang.locator(`[data-ma-banh="${ma}"]`).waitFor();
        }
        assert.equal(await trang.locator('[data-noi-dung-banh] [data-ma-banh]').count(), cacMaTrangChu.length);
        soTruongHopDat++;

        await trang.route('**/api/banh/tim-kiem?**', tuyen => tuyen.fulfill({
            status: 200, contentType: 'application/json', body: JSON.stringify({ cacBanh: [], cacDanhMuc: [] })
        }));
        await trang.goto('http://127.0.0.1:4173/Web/#menu');
        await trang.getByRole('heading', { name: 'Lò chưa có bánh để hiển thị', exact: true }).waitFor();
        assert.equal(await trang.locator('[data-ma-banh]').count(), 0);
        await trang.unroute('**/api/banh/tim-kiem?**');
        soTruongHopDat++;

        await trang.route('**/api/banh', tuyen => tuyen.fulfill({ status: 503 }));
        await trang.goto('http://127.0.0.1:4173/Web/#home');
        await trang.getByRole('heading', { name: 'Chưa tải được thông tin bánh', exact: true }).waitFor();
        assert.equal(await trang.locator('[data-ma-banh]').count(), 0);
        await trang.unroute('**/api/banh');
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).click();
        await trang.locator('[data-ma-banh]').first().waitFor();
        soTruongHopDat++;

        await moMenu();
        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 900 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
            await trang.locator('body').click({ position: { x: 2, y: 2 } });
        }
        soTruongHopDat++;

        await trang.route('**/api/banh', async tuyen => {
            await new Promise(tiepTuc => setTimeout(tiepTuc, 600));
            try {
                await tuyen.continue();
            } catch {
                // Điều hướng đã hủy yêu cầu catalog đang chờ.
            }
        });
        await trang.goto('http://127.0.0.1:4173/Web/#home');
        await trang.evaluate(() => { location.hash = 'login'; });
        await trang.locator('form[data-form="login"]').waitFor();
        await trang.waitForTimeout(900);
        assert.equal(await trang.locator('[data-ma-banh]').count(), 0);
        assert.equal(await trang.locator('form[data-form="login"]').count(), 1);
        soTruongHopDat++;

        assert.deepEqual(loiJavaScript, []);
        console.log(`ĐẠT: ${soTruongHopDat} trường hợp Web UC-04 (API thật, 375/768/1440 px).`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT: ' + loi.name);
    console.error(loi.stack?.split('\n').filter(dong => /^\s+at /.test(dong)).slice(0, 2).join('\n'));
    process.exitCode = 1;
});
