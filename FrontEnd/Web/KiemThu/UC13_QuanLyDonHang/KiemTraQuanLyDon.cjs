const assert = require('node:assert/strict');
const fs = require('node:fs');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Chỉ kiểm tra Web UC-13 bằng dữ liệu và tài khoản tạm của bộ kiểm tra BackEnd. */
async function chay() {
    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHop = 0;
    try {
        trinhDuyet = await layPlaywright().chromium.launch({ headless: true,
            executablePath: process.env.LOVISONG_BROWSER || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe' });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1050 } });
        trang.setDefaultTimeout(12000);
        const loiJs = [];
        trang.on('pageerror', loi => loiJs.push(loi.message));
        await trang.addInitScript(api => {
            const theoDoi = new MutationObserver(() => {
                const meta = document.querySelector('meta[name="dia-chi-api"]');
                if (meta) { meta.content = api; theoDoi.disconnect(); }
            });
            theoDoi.observe(document, { childList: true, subtree: true });
        }, process.env.LOVISONG_API_URL);
        await trang.goto('http://127.0.0.1:4173/Web/NhanVien/TrangNhanVien.html');
        await trang.locator('[name="username"]').fill(process.env.LOVISONG_TEN_NV);
        await trang.locator('[name="password"]').fill(process.env.LOVISONG_MAT_KHAU_THU);
        await trang.locator('[data-form="login"] [type="submit"]').click();
        const maCho = process.env.LOVISONG_DON_CHO;
        const maLoi = process.env.LOVISONG_DON_LOI;
        const maThatBai = process.env.LOVISONG_DON_THAT_BAI;
        await trang.locator(`[data-don-13="${maCho}"]`).waitFor();
        assert.equal(await trang.locator('#trang-thai-don-13').inputValue(), 'CHO_XAC_NHAN');
        soTruongHop++;

        /** Đổi bộ lọc và chờ danh sách thật hoàn tất. */
        async function loc(trangThai, tuKhoa = '', loiMang = false) {
            await trang.locator('#trang-thai-don-13').selectOption(trangThai);
            await trang.locator('#tu-khoa-don-13').fill(tuKhoa);
            const phanHoi = loiMang ? null : trang.waitForResponse(p => p.url().includes('/api/nhan-vien/don-hang?') && p.request().method() === 'GET');
            await trang.locator('#loc-don-13 [type="submit"]').click();
            await phanHoi;
            await trang.waitForFunction(() => !document.querySelector('#loc-don-13 button').disabled);
        }

        /** Mở chi tiết và biểu mẫu bằng các nút thật. */
        async function mo(maDon, thaoTac) {
            await trang.locator(`[data-don-13="${maDon}"]`).click();
            try {
                await trang.locator('#modal[open]').waitFor();
            } catch (loi) {
                fs.mkdirSync('BackEnd/KiemThu/UC13_QuanLyDonHang/obj/DoiChieu', { recursive: true });
                await trang.screenshot({ path: 'BackEnd/KiemThu/UC13_QuanLyDonHang/obj/DoiChieu/Web-LoiMoDon.png', fullPage: true });
                throw new Error(`Mở đơn ${maDon}/${thaoTac || 'chi-tiet'} sau ${soTruongHop} trường hợp: `
                    + await trang.locator('#thong-bao-don-13').innerText() + ' · JS: ' + loiJs.join(', '));
            }
            await trang.locator('#thao-tac-don-13').waitFor({ state: 'attached' });
            if (thaoTac) {
                await trang.locator(`[data-thao-tac-don-13="${thaoTac}"]`).click();
                await trang.locator('#xu-ly-don-13').waitFor();
            }
        }

        /** Gửi biểu mẫu và chờ mã HTTP, không in dữ liệu đăng nhập. */
        async function luu(maMongDoi = 204, haiLan = false) {
            const phanHoi = trang.waitForResponse(p => p.request().method() === 'POST' && p.url().includes('/api/nhan-vien/don-hang/'));
            if (haiLan) await trang.locator('#xu-ly-don-13 [type="submit"]').evaluate(nut => { nut.click(); nut.click(); });
            else await trang.locator('#xu-ly-don-13 [type="submit"]').click();
            assert.equal((await phanHoi).status(), maMongDoi);
            if (maMongDoi === 204) {
                await trang.waitForFunction(() => !document.querySelector('#modal').open && !document.querySelector('#loc-don-13 button').disabled);
            }
        }

        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 1050 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Tràn ngang tại ' + chieuRong);
        }
        soTruongHop++;
        await mo(maCho);
        assert.match(await trang.locator('#modal').innerText(), /Người nhận <b>thử<\/b>/);
        assert.match(await trang.locator('#modal').innerText(), /Ghi chú gốc <script>/);
        assert.equal(await trang.locator('#modal script').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        let soQuyetDinh = 0;
        trang.on('request', p => {
            if (p.method() === 'POST' && p.url().endsWith(`/${maCho}/quyet-dinh`)) soQuyetDinh++;
        });
        await mo(maCho, 'xac-nhan');
        await luu(204, true);
        assert.equal(soQuyetDinh, 1, 'Bấm hai lần chỉ gửi một quyết định');
        await loc('DA_XAC_NHAN');
        await mo(maCho, 'chuan-bi');
        await luu();
        soTruongHop++;

        await loc('DANG_LAM');
        await mo(maCho, 'ban-giao');
        await trang.locator('#nguoi-giao-13').selectOption(process.env.LOVISONG_MA_GIAO);
        await trang.locator('#xu-ly-don-13 [type="submit"]').click();
        assert.equal(await trang.locator('#xu-ly-don-13').count(), 1, 'Chưa bàn giao thực tế không được gửi');
        await trang.locator('[name="daBanGiao"]').check();
        await luu();
        await loc('DANG_GIAO');
        await mo(maCho);
        assert.match(await trang.locator('#modal').innerText(), /Lần 1/);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        await loc('GIAO_THAT_BAI');
        await mo(maThatBai, 'huong-xu-ly');
        await trang.locator('#ghi-chu-don-13').fill('Đã gọi khách <script>window.maDoc=1</script>');
        await luu();
        await mo(maThatBai);
        assert.match(await trang.locator('#modal').innerText(), /Đã gọi khách <script>/);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        await mo(maThatBai, 'tra-banh');
        assert.equal(await trang.locator('[data-banh-hu]').count(), 2);
        await trang.locator('[data-banh-hu]').first().fill('1');
        await trang.locator('#ghi-chu-don-13').fill('Đã kiểm kê: một bánh hư, phần còn lại bán được.');
        await trang.locator('#xu-ly-don-13 [type="submit"]').click();
        assert.equal(await trang.locator('#xu-ly-don-13').count(), 1, 'Chưa nhận bánh không được hủy');
        await trang.locator('[name="daNhanBanh"]').check();
        await luu();
        await loc('DA_HUY');
        await mo(maThatBai);
        assert.match(await trang.locator('#modal').innerText(), /Đã hủy/);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        await loc('CHO_XAC_NHAN');
        await mo(maLoi, 'tu-choi');
        await trang.locator('#ghi-chu-don-13').fill('   ');
        await luu(400);
        await trang.waitForFunction(() => !document.querySelector('#xu-ly-don-13 [type="submit"]').disabled);
        assert.equal(await trang.locator('#ghi-chu-don-13').inputValue(), '   ');
        await trang.locator('#ghi-chu-don-13').fill('Từ chối từ biểu mẫu cũ');
        const doiQuyetDinh = await fetch(new URL(`/api/nhan-vien/don-hang/${maLoi}/quyet-dinh`, process.env.LOVISONG_API_URL), {
            method: 'POST', headers: { Authorization: 'Bearer ' + process.env.LOVISONG_TOKEN_NV2, 'Content-Type': 'application/json' }, body: JSON.stringify({ DongY: true })
        });
        assert.equal(doiQuyetDinh.status, 204);
        await luu(409);
        assert.equal(await trang.locator('#xu-ly-don-13 [type="submit"]').isDisabled(), true);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        await loc('', 'KHONG_CO_' + Date.now());
        assert.equal(await trang.locator('[data-don-13]').count(), 0);
        assert.match(await trang.locator('#thong-bao-don-13').innerText(), /Không có đơn phù hợp/);
        await trang.route('**/api/nhan-vien/don-hang?*', tuyen => tuyen.abort());
        await loc('', '', true);
        assert.match(await trang.locator('#thong-bao-don-13').innerText(), /Không kết nối/);
        await trang.unroute('**/api/nhan-vien/don-hang?*');
        await loc('', 'Người nhận <b>thử</b>');
        assert.ok(await trang.locator('[data-don-13]').count() >= 3);
        soTruongHop++;

        fs.mkdirSync('BackEnd/KiemThu/UC13_QuanLyDonHang/obj/DoiChieu', { recursive: true });
        await trang.screenshot({ path: 'BackEnd/KiemThu/UC13_QuanLyDonHang/obj/DoiChieu/Web-QuanLyDon.png', fullPage: true });
        await trang.locator('[data-action="customer-logout"]').click();
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('#trang-quan-ly-don').count(), 0);
        assert.deepEqual(loiJs, []);
        soTruongHop++;
        console.log(`ĐẠT: ${soTruongHop} trường hợp Web UC-13.`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT: ' + loi.message);
    process.exitCode = 1;
});
