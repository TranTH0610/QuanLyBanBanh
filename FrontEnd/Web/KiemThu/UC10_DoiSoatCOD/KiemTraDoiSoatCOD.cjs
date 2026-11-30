const assert = require('node:assert/strict');
const fs = require('node:fs');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Kiểm tra riêng Web UC-10 với khoản thu và tài khoản tạm do BackEnd chuẩn bị. */
async function chay() {
    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHop = 0;
    try {
        trinhDuyet = await layPlaywright().chromium.launch({
            executablePath: process.env.LOVISONG_BROWSER || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
            headless: true
        });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1000 } });
        trang.setDefaultTimeout(12000);
        const loiJs = [];
        trang.on('pageerror', loi => loiJs.push(loi.message));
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
        await trang.goto('http://127.0.0.1:4173/Web/NhanVien/TrangNhanVien.html#staff/cod');
        await trang.locator('[name="username"]').fill(process.env.LOVISONG_TEN_NV);
        await trang.locator('[name="password"]').fill(process.env.LOVISONG_MAT_KHAU_THU);
        await trang.locator('[data-form="login"] [type="submit"]').click();
        await trang.locator('a[href="#staff/cod"]').first().click();
        const maPhieu = process.env.LOVISONG_MA_PHIEU;
        const nutKhoan = trang.locator(`[data-khoan-cod="${maPhieu}"]`);
        await nutKhoan.waitFor();
        assert.equal(await nutKhoan.innerText(), 'Nhận tiền');
        soTruongHop++;

        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 1000 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Tràn ngang tại ' + chieuRong);
        }
        soTruongHop++;
        let soPost = 0;
        trang.on('request', yeuCau => {
            if (yeuCau.method() === 'POST' && yeuCau.url().includes('/ban-giao-cod/')) soPost++;
        });
        await nutKhoan.click();
        await trang.locator('#nhan-tien-cod').waitFor();
        await trang.locator('#cod-thuc-nhan').fill('1.25');
        await trang.locator('#nhan-tien-cod [type="submit"]').click();
        assert.equal(soPost, 0, 'Chưa xác nhận nhận tiền phải chặn gửi');
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        assert.equal(soPost, 0, 'Đóng form không được ghi tiền');
        soTruongHop++;

        await nutKhoan.click();
        await trang.locator('#cod-thuc-nhan').fill('1.25');
        await trang.locator('#nhan-tien-cod [name="daNhanTien"]').check();
        const doiLuu = trang.waitForResponse(phanHoi => phanHoi.request().method() === 'POST' && phanHoi.url().includes('/ban-giao-cod/'));
        await trang.locator('#nhan-tien-cod [type="submit"]').evaluate(nut => { nut.click(); nut.click(); });
        assert.equal((await doiLuu).status(), 204);
        await trang.waitForFunction(ma => document.querySelector(`[data-khoan-cod="${ma}"]`)?.textContent === 'Chi tiết', maPhieu);
        assert.equal(soPost, 1, 'Bấm hai lần chỉ được gửi một POST');
        soTruongHop++;

        await nutKhoan.click();
        await trang.locator('#modal[open]').waitFor();
        assert.match(await trang.locator('#modal').innerText(), /1,25 ₫/);
        assert.match(await trang.locator('#modal').innerText(), /Thiếu tiền/);
        assert.equal(await trang.locator('#nhan-tien-cod').count(), 0);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        await trang.locator('#cod-tu-khoa').fill('KHONG_CO_' + Date.now());
        await trang.locator('#loc-cod [type="submit"]').click();
        await trang.getByText('Không có khoản COD phù hợp.', { exact: true }).waitFor();
        assert.equal(await trang.locator('[data-khoan-cod]').count(), 0);
        soTruongHop++;
        await trang.locator('#cod-tu-khoa').fill('');
        await trang.locator('#cod-trang-thai').selectOption('received');
        await trang.locator('#loc-cod [type="submit"]').click();
        await nutKhoan.waitFor();
        soTruongHop++;

        await trang.route('**/api/doi-soat-cod?*', tuyen => tuyen.abort());
        await trang.locator('#loc-cod [type="submit"]').click();
        await trang.waitForFunction(() => document.querySelector('#thong-bao-cod')?.textContent.includes('Không kết nối'));
        assert.equal(await trang.locator('[data-khoan-cod]').count(), 0);
        await trang.unroute('**/api/doi-soat-cod?*');
        await trang.locator('#loc-cod [type="submit"]').click();
        await nutKhoan.waitFor();
        soTruongHop++;

        fs.mkdirSync('BackEnd/KiemThu/UC10_DoiSoatCOD/obj/DoiChieu', { recursive: true });
        await trang.screenshot({ path: 'BackEnd/KiemThu/UC10_DoiSoatCOD/obj/DoiChieu/Web-DoiSoat.png', fullPage: true });
        assert.deepEqual(loiJs, []);
        await trang.locator('[data-action="customer-logout"]').click();
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('#trang-cod').count(), 0);
        soTruongHop++;
        console.log(`ĐẠT: ${soTruongHop} trường hợp Web UC-10.`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT: ' + loi.message);
    process.exitCode = 1;
});
