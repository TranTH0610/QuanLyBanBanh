const assert = require('node:assert/strict');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Kiểm tra UC-05 gọi API thật, kết hợp/bỏ lọc và đi tiếp tới chi tiết/giỏ. */
async function chay() {
    const { chromium } = layPlaywright();
    const cacMa = JSON.parse(process.env.LOVISONG_KIEM_THU_CAC_BANH || '{}');
    const tienTo = process.env.LOVISONG_KIEM_THU_TIEN_TO;
    const tenDanhMuc = process.env.LOVISONG_KIEM_THU_TEN_DANH_MUC;
    const maTrong = process.env.LOVISONG_KIEM_THU_DANH_MUC_TRONG;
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
        const cacYeuCau = [];
        trang.on('pageerror', loi => loiJavaScript.push(loi.name));
        trang.on('request', yeuCau => {
            if (yeuCau.url().includes('/api/banh/tim-kiem?')) {
                cacYeuCau.push(new URL(yeuCau.url()));
            }
        });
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

        /** Chờ menu mới hoàn thành cả yêu cầu API và dựng form; không dùng chờ thời gian cố định. */
        async function doiMenu(thaoTac) {
            const phanHoi = trang.waitForResponse(ketQua => ketQua.url().includes('/api/banh/tim-kiem?'));
            await thaoTac();
            await phanHoi;
            await trang.locator('#catalog-filter').waitFor();
            await trang.waitForFunction(() => !document.querySelector('[data-noi-dung-banh]')?.hasAttribute('aria-busy'));
        }

        /** Đổi hash để giữ phiên/cơ chế hủy yêu cầu của router. */
        async function moMenu(thamSo) {
            await doiMenu(() => trang.evaluate(giaTri => { location.hash = 'menu?' + giaTri; }, thamSo));
        }

        await doiMenu(() => trang.goto('http://127.0.0.1:4173/Web/#menu'));
        assert.ok(cacYeuCau.length > 0);
        assert.equal(await trang.locator(`[data-ma-banh="${cacMa.tamNgung}"]`).count(), 0);
        soTruongHopDat++;

        await trang.locator('#search').fill(tienTo + ' bÁnH');
        await doiMenu(() => trang.getByRole('button', { name: 'Tìm bánh', exact: true }).click());
        assert.equal(cacYeuCau.at(-1).searchParams.get('tuKhoa'), tienTo + ' bÁnH');
        assert.equal(await trang.locator('[data-ma-banh]').count(), 1);
        assert.equal(await trang.locator(`[data-ma-banh="${cacMa.conHang}"]`).count(), 1);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHopDat++;

        await doiMenu(() => trang.getByRole('link', { name: tenDanhMuc, exact: true }).click());
        const maDanhMuc = cacYeuCau.at(-1).searchParams.get('maDanhMuc');
        assert.match(maDanhMuc, /^\d+$/);
        assert.equal(cacYeuCau.at(-1).searchParams.get('tuKhoa'), tienTo + ' bÁnH');
        assert.equal(await trang.locator('[data-ma-banh]').count(), 1);
        assert.equal(await trang.locator('.chip.active').innerText(), tenDanhMuc);
        soTruongHopDat++;

        await trang.locator('#search').fill('');
        await doiMenu(() => trang.getByRole('button', { name: 'Tìm bánh', exact: true }).click());
        assert.equal(await trang.locator('[data-ma-banh]').count(), 6);
        assert.equal(cacYeuCau.at(-1).searchParams.get('maDanhMuc'), maDanhMuc);
        assert.equal(await trang.locator(`[data-ma-banh="${cacMa.hetTrangThai}"] button`).isDisabled(), true);
        soTruongHopDat++;

        await doiMenu(() => trang.getByRole('link', { name: tienTo + ' Danh mục trống', exact: true }).click());
        assert.equal(cacYeuCau.at(-1).searchParams.get('maDanhMuc'), maTrong);
        await trang.getByRole('heading', { name: 'Chưa tìm thấy chiếc bánh này' }).waitFor();
        assert.equal(await trang.locator('[data-ma-banh]').count(), 0);
        await doiMenu(() => trang.getByRole('link', { name: 'Tất cả bánh', exact: true }).click());
        assert.equal(cacYeuCau.at(-1).searchParams.has('maDanhMuc'), false);
        soTruongHopDat++;

        await moMenu(new URLSearchParams({ q: '%', category: maDanhMuc }).toString());
        await trang.getByRole('heading', { name: 'Chưa tìm thấy chiếc bánh này' }).waitFor();
        assert.equal(await trang.locator('#search').inputValue(), '%');
        soTruongHopDat++;

        await moMenu(new URLSearchParams({ q: '<script>window.maDoc=1</script>' }).toString());
        assert.equal(await trang.locator('#search').inputValue(), '<script>window.maDoc=1</script>');
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHopDat++;

        for (const width of [375, 768, 1440]) {
            await trang.setViewportSize({ width, height: 950 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
            soTruongHopDat++;
        }

        await moMenu(new URLSearchParams({ q: tienTo, category: maDanhMuc, sort: 'asc' }).toString());
        assert.equal(await trang.locator('#sort').inputValue(), 'asc');
        await trang.locator(`[data-ma-banh="${cacMa.conHang}"] h3 a`).click();
        await trang.locator('.detail-body h1').waitFor();
        assert.match(await trang.locator('.detail-body h1').innerText(), /Bánh <img src=x/);
        await trang.locator('[data-nut-dat-banh]').click();
        await trang.waitForURL('**/#login?next=cart');
        soTruongHopDat++;

        // Lỗi API phải có thử lại, bộ lọc vẫn nằm trên URL và được khôi phục sau lần tải thành công.
        const mauApi = '**/api/banh/tim-kiem?**';
        await trang.route(mauApi, xuLy => xuLy.fulfill({ status: 503,
            contentType: 'application/problem+json', body: JSON.stringify({ title: 'Lỗi tìm kiếm thử' }) }));
        await trang.evaluate(q => { location.hash = 'menu?' + new URLSearchParams({ q }); }, tienTo);
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).waitFor();
        await trang.unroute(mauApi);
        await doiMenu(() => trang.getByRole('button', { name: 'Thử lại', exact: true }).click());
        assert.equal(await trang.locator('#search').inputValue(), tienTo);
        soTruongHopDat++;

        await trang.evaluate(() => { location.hash = 'menu?category=abc'; });
        await trang.getByRole('heading', { name: 'Bộ lọc chưa hợp lệ', exact: true }).waitFor();
        assert.equal(await trang.locator('[data-ma-banh]').count(), 0);
        soTruongHopDat++;

        // Giữ phản hồi tìm kiếm cũ, đổi trang rồi trả lại để xác nhận không ghi đè nội dung mới.
        let traPhanHoiCu;
        let daNhanYeuCau;
        const choYeuCau = new Promise(xong => { daNhanYeuCau = xong; });
        await trang.route(mauApi, async xuLy => {
            await new Promise(xong => {
                traPhanHoiCu = xong;
                daNhanYeuCau();
            });
            await xuLy.fulfill({ status: 200, contentType: 'application/json',
                body: JSON.stringify({ cacBanh: [], cacDanhMuc: [] }) }).catch(() => {});
        });
        await trang.evaluate(() => { location.hash = 'menu?q=cho'; });
        await choYeuCau;
        await trang.evaluate(() => { location.hash = 'login'; });
        await trang.locator('[data-form="login"]').waitFor();
        traPhanHoiCu();
        await trang.unroute(mauApi);
        assert.equal(await trang.locator('[data-form="login"]').count(), 1);
        assert.deepEqual(loiJavaScript, []);
        soTruongHopDat++;

        console.log(`ĐẠT: ${soTruongHopDat} trường hợp Web UC-05.`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error(loi.message);
    process.exitCode = 1;
});
