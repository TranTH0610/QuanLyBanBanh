const assert = require('node:assert/strict');
const fs = require('node:fs');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Chỉ kiểm tra trang tra cứu khách UC-14, dùng API thật và tài khoản tạm. */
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
        await trang.locator('.sidebar a[href="#staff/customers"]').click();
        const maKhach = process.env.LOVISONG_MA_KHACH;
        await trang.locator(`[data-khach-14="${maKhach}"]`).waitFor();

        /** Tìm bằng form thật và chờ giao diện kết thúc yêu cầu. */
        async function tim(tuKhoa) {
            await trang.locator('#tu-khoa-khach-14').fill(tuKhoa);
            const phanHoi = trang.waitForResponse(p => p.url().includes('/api/quan-ly-khach-hang?'));
            await trang.locator('#tim-khach-hang-14 button').click();
            await phanHoi;
            await trang.waitForFunction(() => !document.querySelector('#tim-khach-hang-14 button').disabled);
        }

        await tim('KH' + maKhach);
        assert.equal(await trang.locator('[data-khach-14]').count(), 1);
        assert.match(await trang.locator('#danh-sach-khach-14').innerText(), /Khách UC14 <b>thử<\/b>/);
        assert.equal(await trang.locator('#danh-sach-khach-14 b').count(), 0);
        await trang.locator(`[data-khach-14="${maKhach}"]`).click();
        await trang.locator('#modal[open]').waitFor();
        assert.equal(await trang.locator('#modal tbody tr').count(), 1);
        assert.match(await trang.locator('#modal').innerText(), /Chờ xác nhận/);
        assert.equal(await trang.locator('#modal input, #modal textarea, #modal select').count(), 0);
        assert.equal(await trang.getByRole('button', { name: /Khóa|Xác nhận mở/ }).count(), 0);
        await trang.locator('#modal [data-action="close-modal"]').click();

        const thuMuc = 'BackEnd/KiemThu/UC14_QuanLyKhachHang/obj/DoiChieu';
        fs.mkdirSync(thuMuc, { recursive: true });
        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 1000 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Tràn ngang ' + chieuRong);
            await trang.screenshot({ path: `${thuMuc}/Web-KhachHang-${chieuRong}.png`, fullPage: true });
        }
        await tim('khong-khop-' + maKhach);
        assert.equal(await trang.locator('[data-khach-14]').count(), 0);
        assert.match(await trang.locator('#thong-bao-khach-14').innerText(), /Không tìm thấy/);
        const mauApi = '**/api/quan-ly-khach-hang?*';
        await trang.route(mauApi, luong => luong.abort());
        await trang.locator('#tim-khach-hang-14 button').click();
        await trang.waitForFunction(() => document.querySelector('#thong-bao-khach-14').textContent.includes('thử lại'));
        assert.equal(await trang.locator('[data-khach-14]').count(), 0);
        await trang.unroute(mauApi);
        await tim('KH' + maKhach);
        assert.equal(await trang.locator('[data-khach-14]').count(), 1);
        await trang.locator('[data-action="customer-logout"]').click();
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('#trang-khach-hang-14').count(), 0);
        assert.deepEqual(cacLoi, []);
        console.log('ĐẠT: Web UC-14 — tra cứu, hồ sơ, quyền chỉ đọc, escape HTML, ba kích thước, trống/lỗi/thử lại và đăng xuất.');
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => { console.error(loi.message); process.exitCode = 1; });
