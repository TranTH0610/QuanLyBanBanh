const assert = require('node:assert/strict');
const fs = require('node:fs');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Chỉ kiểm tra trang tồn UC-15.4 qua API thật và dữ liệu riêng. */
async function chay() {
    const preview = await moPreview();
    let trinhDuyet;
    try {
        trinhDuyet = await layPlaywright().chromium.launch({ headless: true,
            executablePath: process.env.LOVISONG_BROWSER || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe' });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1000 } });
        trang.setDefaultTimeout(12000);
        const cacLoi = [];
        trang.on('pageerror', loi => cacLoi.push(loi.message));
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
        await trang.locator('#trang-quan-ly-don').waitFor();
        await trang.locator('.sidebar a[href="#staff/stock"]').click();
        await trang.waitForFunction(() => document.querySelector('#thong-bao-ton-15')?.textContent.includes('loại bánh'));
        await trang.locator('#ma-banh-15').fill(process.env.LOVISONG_MA_BANH);

        /** Gửi form và chờ API cập nhật bảng, không kiểm tra UC khác. */
        async function tim() {
            const phanHoi = trang.waitForResponse(p => p.url().includes('/api/quan-ly-banh?'));
            await trang.locator('#tra-cuu-ton-15 button').click();
            await phanHoi;
            await trang.waitForFunction(() => !document.querySelector('#tra-cuu-ton-15 button').disabled);
        }
        await tim();
        assert.equal(await trang.locator('#danh-sach-ton-15 tbody tr').count(), 1);
        assert.match(await trang.locator('#danh-sach-ton-15').innerText(), /<img src=x/);
        assert.equal(await trang.locator('#danh-sach-ton-15 img').count(), 0);
        assert.equal(await trang.locator('#danh-sach-ton-15 button').count(), 0);
        const cacO = await trang.locator('#danh-sach-ton-15 tbody td').allTextContents();
        assert.equal(Number(cacO[1]) - Number(cacO[2]), Number(cacO[3]));
        const danhMuc = await trang.locator('#danh-muc-ton-15 option').nth(1).getAttribute('value');
        await trang.locator('#danh-muc-ton-15').selectOption(danhMuc);
        await tim();
        await trang.locator('#danh-muc-ton-15').selectOption('');
        await tim();
        const thuMuc = 'BackEnd/KiemThu/UC15_QuanLyBanh/obj/DoiChieu';
        fs.mkdirSync(thuMuc, { recursive: true });
        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 1000 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Tràn ngang ' + chieuRong);
            await trang.screenshot({ path: `${thuMuc}/Web-Ton-${chieuRong}.png`, fullPage: true });
        }
        await trang.locator('#ma-banh-15').fill('');
        await trang.locator('#ten-banh-15').fill('khong-khop-' + process.env.LOVISONG_TIEN_TO);
        await tim();
        assert.match(await trang.locator('#thong-bao-ton-15').innerText(), /Không tìm thấy/);
        const mauApi = '**/api/quan-ly-banh?*';
        await trang.route(mauApi, luong => luong.abort());
        await trang.locator('#tra-cuu-ton-15 button').click();
        await trang.waitForFunction(() => document.querySelector('#thong-bao-ton-15').textContent.includes('thử lại'));
        assert.equal(await trang.locator('#danh-sach-ton-15 tbody').count(), 0);
        await trang.unroute(mauApi);
        await trang.locator('#ten-banh-15').fill(process.env.LOVISONG_TIEN_TO);
        await tim();
        assert.match(await trang.locator('#danh-sach-ton-15').innerText(), /ngừng bán|chưa có|Chưa có/);
        await trang.locator('[data-action="customer-logout"]').click();
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('#trang-ton-15').count(), 0);
        assert.deepEqual(cacLoi, []);
        console.log('ĐẠT: Web UC-15 — tên/mã/danh mục, khả dụng thật, chỉ đọc, cảnh báo, escape HTML, ba kích thước, trống/lỗi/thử lại và đăng xuất.');
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => { console.error(loi.message); process.exitCode = 1; });
