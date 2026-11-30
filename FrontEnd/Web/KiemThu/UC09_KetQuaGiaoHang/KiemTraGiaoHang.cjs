const assert = require('node:assert/strict');
const fs = require('node:fs');
const { moPreview, layPlaywright } = require('../DungChung/MayChuWeb.cjs');

/** Chỉ kiểm tra UI UC-09 với phân công và tài khoản tạm do bộ kiểm tra BackEnd chuẩn bị. */
async function chay() {
    const preview = await moPreview();
    const { chromium } = layPlaywright();
    let trinhDuyet;
    let soTruongHop = 0;
    try {
        trinhDuyet = await chromium.launch({ executablePath: process.env.LOVISONG_BROWSER
            || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', headless: true });
        const trang = await trinhDuyet.newPage({ viewport: { width: 1440, height: 1000 } });
        trang.setDefaultTimeout(12000);
        const cacLoiJs = [];
        trang.on('pageerror', loi => cacLoiJs.push(loi.name));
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
        const maThanhCong = process.env.LOVISONG_LAN_THANH_CONG;
        const maThatBai = process.env.LOVISONG_LAN_THAT_BAI;
        const tien = process.env.LOVISONG_TONG_COD;
        let soPostThanhCong = 0;
        let soPostThatBai = 0;
        trang.on('request', yeuCau => {
            if (yeuCau.method() === 'POST' && yeuCau.url().endsWith('/thanh-cong')) {
                soPostThanhCong++;
            }
            if (yeuCau.method() === 'POST' && yeuCau.url().endsWith('/that-bai')) {
                soPostThatBai++;
            }
        });

        /** Đăng nhập thật ở trang riêng; hai người giao có phân công khác nhau. */
        async function dangNhap(hauTo) {
            await trang.locator('[name="username"]').fill(process.env.LOVISONG_KHACH_THU + 'gh_' + hauTo);
            await trang.locator('[name="password"]').fill(process.env.LOVISONG_MAT_KHAU_THU);
            await trang.locator('[data-form="login"] button[type="submit"]').click();
            await trang.locator('.delivery-layout').waitFor();
        }

        await trang.goto('http://127.0.0.1:4173/Web/NguoiGiaoHang/TrangGiaoHang.html');
        await trang.locator('[data-form="login"]').waitFor();
        assert.equal(await trang.locator('[data-lan-giao]').count(), 0);
        await dangNhap('b');
        await trang.getByRole('heading', { name: 'Chưa có đơn được phân công phù hợp' }).waitFor();
        soTruongHop++;

        await trang.locator('[data-action="customer-logout"]').click();
        await dangNhap('a');
        await trang.locator(`[data-lan-giao="${maThanhCong}"]`).waitFor();
        assert.equal(await trang.locator('[data-lan-giao]').count(), 2);
        const tongCODHienThi = new Intl.NumberFormat('vi-VN', {
            style: 'currency', currency: 'VND', minimumFractionDigits: 2, maximumFractionDigits: 2
        }).format(Number(tien));
        assert.equal(await trang.locator(`[data-lan-giao="${maThanhCong}"] .cod-amount strong`).innerText(), tongCODHienThi);
        assert.match(await trang.locator('[data-noi-dung-giao-hang]').innerText(), /Người nhận <b>thử<\/b>/);
        assert.equal(await trang.locator('[data-noi-dung-giao-hang] script').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHop++;

        for (const chieuRong of [375, 768, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 1000 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true,
                'Không tràn ngang tại ' + chieuRong);
        }
        fs.mkdirSync('BackEnd/KiemThu/UC09_KetQuaGiaoHang/obj/DoiChieu', { recursive: true });
        await trang.screenshot({ path: 'BackEnd/KiemThu/UC09_KetQuaGiaoHang/obj/DoiChieu/Web-GiaoHang.png', fullPage: true });
        soTruongHop++;

        await trang.locator(`[data-lan-giao="${maThanhCong}"] [data-action="xem-lan-giao"]`).click();
        await trang.locator('#modal[open]').waitFor();
        assert.match(await trang.locator('#modal').innerText(), /Địa chỉ snapshot giao thử/);
        assert.match(await trang.locator('#modal').innerText(), /Giữ nguyên hộp <script>/);
        assert.equal(await trang.locator('#modal script').count(), 0);
        await trang.locator('#modal [data-action="close-modal"]').first().click();
        soTruongHop++;

        // Lỗi đọc không thay bằng dữ liệu mẫu; Thử lại đọc lại API thật.
        await trang.route('**/api/nguoi-giao-hang/lan-giao', async tuyen => {
            await tuyen.fulfill({ status: 503, contentType: 'application/problem+json', body: JSON.stringify({ title: 'Lỗi tải phân công thử' }) });
        }, { times: 1 });
        await trang.locator('[data-action="tai-lai-giao-hang"]').click();
        await trang.getByRole('alert').filter({ hasText: 'Lỗi tải phân công thử' }).waitFor();
        assert.equal(await trang.locator('[data-lan-giao]').count(), 0);
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).click();
        await trang.locator(`[data-lan-giao="${maThanhCong}"]`).waitFor();
        soTruongHop++;

        await trang.locator(`[data-lan-giao="${maThanhCong}"] [data-action="bao-giao-thanh-cong"]`).click();
        await trang.locator('[data-form="giao-thanh-cong-that"]').waitFor();
        await trang.locator('#modal').getByRole('button', { name: 'Quay lại', exact: true }).click();
        assert.equal(soPostThanhCong, 0);
        soTruongHop++;

        await trang.locator(`[data-lan-giao="${maThanhCong}"] [data-action="bao-giao-thanh-cong"]`).click();
        await trang.locator('[name="soTienThu"]').fill(tien);
        await trang.getByRole('button', { name: 'Xác nhận hoàn thành', exact: true }).click();
        assert.equal(soPostThanhCong, 0);
        soTruongHop++;

        await trang.locator('[name="daGiaoVaThuTien"]').check();
        await trang.locator('[name="soTienThu"]').fill('1');
        await trang.getByRole('button', { name: 'Xác nhận hoàn thành', exact: true }).click();
        await trang.locator('[data-form-error]').waitFor();
        assert.match(await trang.locator('[data-form-error]').innerText(), /tổng COD/);
        assert.equal(await trang.locator('[name="soTienThu"]').inputValue(), '1');
        soTruongHop++;

        await trang.route('**/api/nguoi-giao-hang/lan-giao/' + maThanhCong + '/thanh-cong', async tuyen => {
            await tuyen.fulfill({ status: 409, contentType: 'application/problem+json', body: JSON.stringify({ title: 'Lần giao vừa được xử lý' }) });
        }, { times: 1 });
        await trang.locator('[name="soTienThu"]').fill(tien);
        await trang.getByRole('button', { name: 'Xác nhận hoàn thành', exact: true }).click();
        await trang.locator(`[data-lan-giao="${maThanhCong}"]`).waitFor();
        assert.equal(soPostThanhCong, 2);
        soTruongHop++;

        // Máy chủ commit nhưng phản hồi bị mất: Web tải lại, không tự ghi thu thêm lần nữa.
        let daCommit;
        let moPhanHoi;
        const choCommit = new Promise(resolve => { daCommit = resolve; });
        const choPhanHoi = new Promise(resolve => { moPhanHoi = resolve; });
        await trang.route('**/api/nguoi-giao-hang/lan-giao/' + maThanhCong + '/thanh-cong', async tuyen => {
            await tuyen.fetch();
            daCommit();
            await choPhanHoi;
            await tuyen.abort('failed');
        }, { times: 1 });
        await trang.locator(`[data-lan-giao="${maThanhCong}"] [data-action="bao-giao-thanh-cong"]`).click();
        await trang.locator('[name="soTienThu"]').fill(tien);
        await trang.locator('[name="daGiaoVaThuTien"]').check();
        await trang.getByRole('button', { name: 'Xác nhận hoàn thành', exact: true }).click();
        await choCommit;
        assert.equal(await trang.getByRole('button', { name: 'Xác nhận hoàn thành', exact: true }).isDisabled(), true);
        await trang.locator('[data-form="giao-thanh-cong-that"]').evaluate(form => form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true })));
        assert.equal(soPostThanhCong, 3);
        moPhanHoi();
        await trang.waitForFunction(ma => !document.querySelector(`[data-lan-giao="${ma}"]`)
            && document.querySelectorAll('[data-lan-giao]').length === 1, maThanhCong);
        await trang.getByRole('link', { name: 'Thành công', exact: true }).click();
        await trang.locator(`[data-lan-giao="${maThanhCong}"]`).waitFor();
        assert.equal(await trang.locator('[data-action="bao-giao-thanh-cong"]').count(), 0);
        assert.match(await trang.locator(`[data-lan-giao="${maThanhCong}"]`).innerText(), /Tiền mặt đã thu/);
        soTruongHop++;

        await trang.getByRole('link', { name: 'Đang giao', exact: true }).click();
        await trang.locator(`[data-lan-giao="${maThatBai}"] [data-action="bao-giao-that-bai"]`).click();
        await trang.getByRole('button', { name: 'Lưu kết quả thất bại', exact: true }).click();
        assert.equal(soPostThatBai, 0);
        await trang.locator('[name="lyDo"]').fill('Không liên hệ được <script>window.maDoc=1</script>');
        await trang.getByRole('button', { name: 'Lưu kết quả thất bại', exact: true }).click();
        await trang.getByRole('heading', { name: 'Chưa có đơn được phân công phù hợp' }).waitFor();
        await trang.getByRole('link', { name: 'Thất bại', exact: true }).click();
        await trang.locator(`[data-lan-giao="${maThatBai}"]`).waitFor();
        assert.match(await trang.locator(`[data-lan-giao="${maThatBai}"]`).innerText(), /Không liên hệ được <script>/);
        assert.equal(await trang.locator('[data-action="bao-giao-that-bai"]').count(), 0);
        assert.equal(await trang.evaluate(() => window.maDoc), undefined);
        soTruongHop++;

        await trang.reload();
        await trang.locator('[data-form="login"]').waitFor();
        await dangNhap('a');
        await trang.getByRole('link', { name: 'Thành công', exact: true }).click();
        await trang.locator(`[data-lan-giao="${maThanhCong}"]`).waitFor();
        soTruongHop++;

        await trang.locator('[data-action="customer-logout"]').click();
        await dangNhap('b');
        await trang.getByRole('heading', { name: 'Chưa có đơn được phân công phù hợp' }).waitFor();
        await trang.getByRole('link', { name: 'Tất cả', exact: true }).click();
        await trang.getByRole('heading', { name: 'Chưa có đơn được phân công phù hợp' }).waitFor();
        assert.equal(await trang.locator('[data-lan-giao]').count(), 0);
        assert.deepEqual(cacLoiJs, []);
        soTruongHop++;
        console.log('ĐẠT: ' + soTruongHop + ' trường hợp Web UC-09.');
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT Web UC-09: ' + loi.message);
    process.exitCode = 1;
});
