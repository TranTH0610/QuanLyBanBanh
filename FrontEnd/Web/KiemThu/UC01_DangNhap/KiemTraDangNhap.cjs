const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');

/** Tìm Playwright được cài trên máy, có thể ghi đè vị trí bằng biến môi trường. */
function timPlaywright() {
    if (process.env.LOVISONG_PLAYWRIGHT) {
        return require(process.env.LOVISONG_PLAYWRIGHT);
    }

    try {
        return require('playwright');
    } catch {
        throw new Error('Cần cấu hình LOVISONG_PLAYWRIGHT để chạy kiểm tra trình duyệt.');
    }
}

/** Mở máy chủ preview nếu chưa có; chỉ dừng tiến trình do lần kiểm tra này tạo. */
async function chuanBiPreview() {
    try {
        const phanHoi = await fetch('http://127.0.0.1:4173/Web/');
        if (phanHoi.ok) {
            return null;
        }
    } catch {
        // Chưa có preview, tạo tiến trình chỉ phục vụ FrontEnd.
    }

    const tienTrinh = spawn(process.execPath, ['FrontEnd/preview.mjs'], {
        windowsHide: true,
        stdio: 'ignore'
    });

    for (let lanCho = 0; lanCho < 40; lanCho++) {
        await new Promise(tiepTuc => setTimeout(tiepTuc, 100));
        try {
            if ((await fetch('http://127.0.0.1:4173/Web/')).ok) {
                return tienTrinh;
            }
        } catch {
            // Chờ máy chủ mở cổng trong giới hạn bốn giây.
        }
    }

    tienTrinh.kill();
    throw new Error('Không mở được preview để kiểm tra đăng nhập.');
}

/** Chỉ kiểm tra UC-01 trên trình duyệt với tài khoản tạm và API thật. */
async function chay() {
    const { chromium } = timPlaywright();
    const tienTo = process.env.LOVISONG_KIEM_THU_TIEN_TO;
    const matKhau = process.env.LOVISONG_KIEM_THU_MAT_KHAU;
    const diaChiApi = process.env.LOVISONG_API_URL;
    assert.ok(tienTo && matKhau && diaChiApi, 'Thiếu cấu hình kiểm tra tạm.');

    const preview = await chuanBiPreview();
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
        trang.on('pageerror', loi => loiJavaScript.push(loi.message));

        // Thay meta trước khi module chạy; tài liệu vẫn tải thật từ địa chỉ loopback.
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

        /** Mở lại form để mỗi trường hợp bắt đầu với bộ nhớ phiên trống. */
        async function moDangNhap(hauTo = 'login') {
            await trang.goto('http://127.0.0.1:4173/Web/#' + hauTo);
            await trang.reload();
            await trang.locator('form[data-form="login"]').waitFor();
        }

        /** Nhập tài khoản tạm qua điều khiển thật, không ghi thông tin xác thực ra log. */
        async function nhapTaiKhoan(hauTo, matKhauNhap = matKhau) {
            await trang.locator('[name="username"]').fill(tienTo + hauTo);
            await trang.locator('[name="password"]').fill(matKhauNhap);
            await trang.locator('form[data-form="login"] button[type="submit"]').click();
        }

        /** Đợi thông báo lỗi và kiểm tra form vẫn dùng được để thử lại. */
        async function choLoi(noiDung) {
            await trang.getByRole('alert').waitFor();
            const thongBao = await trang.getByRole('alert').innerText();
            assert.ok(thongBao.includes(noiDung), 'Thông báo form: ' + thongBao);
            assert.equal(await trang.locator('form[data-form="login"] button').isEnabled(), true);
        }

        await moDangNhap('staff/orders');
        assert.match(trang.url(), /#login\?role=staff$/);
        soTruongHopDat++;

        await trang.evaluate(() => {
            const khoa = 'lo-vi-song-design-v1';
            const duLieu = JSON.parse(localStorage.getItem(khoa) || '{}');
            duLieu.customerSession = true;
            localStorage.setItem(khoa, JSON.stringify(duLieu));
        });
        await moDangNhap('orders');
        assert.equal(await trang.locator('form[data-form="login"]').count(), 1);
        soTruongHopDat++;

        await nhapTaiKhoan('KHACH_HANG', 'sai_mat_khau');
        await choLoi('không đúng');
        assert.equal(await trang.locator('[name="password"]').inputValue(), 'sai_mat_khau');
        soTruongHopDat++;

        for (const [hauTo, thongBao] of [
            ['LOCKED', 'bị khóa'],
            ['INACTIVE', 'ngừng hoạt động'],
            ['ADMIN', 'Windows Forms']
        ]) {
            await nhapTaiKhoan(hauTo);
            await choLoi(thongBao);
            soTruongHopDat++;
        }

        for (const [vaiTro, tuyenMongDoi] of [
            ['KHACH_HANG', '#orders'],
            ['NHAN_VIEN', '#staff/orders'],
            ['GIAO_HANG', '#driver']
        ]) {
            await moDangNhap('login?role=staff');
            await nhapTaiKhoan(vaiTro);
            await trang.waitForURL('**/' + tuyenMongDoi);
            assert.equal(await trang.locator('form[data-form="login"]').count(), 0);
            const luuTru = await trang.evaluate(() => JSON.stringify({ ...localStorage, ...sessionStorage }));
            assert.ok(!luuTru.includes('maTruyCap') && !luuTru.includes(matKhau));
            await trang.locator('[data-action="customer-logout"]').first().click();
            await trang.waitForURL('**/#home');
            soTruongHopDat++;
        }

        await moDangNhap();
        await trang.route('**/api/dang-nhap', tuyen => tuyen.abort('failed'));
        await nhapTaiKhoan('KHACH_HANG');
        await choLoi('Không kết nối');
        await trang.unroute('**/api/dang-nhap');
        soTruongHopDat++;

        let soYeuCau = 0;
        await trang.route('**/api/dang-nhap', async tuyen => {
            soYeuCau++;
            await new Promise(tiepTuc => setTimeout(tiepTuc, 400));
            await tuyen.continue();
        });
        await trang.locator('[name="password"]').fill('sai_mat_khau');
        await trang.locator('[name="password"]').press('Enter');
        await trang.locator('form[data-form="login"]').evaluate(form => {
            form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
        });
        await choLoi('không đúng');
        assert.equal(soYeuCau, 1, 'Không gửi lặp trong lúc chờ.');
        assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
        soTruongHopDat++;

        await trang.unroute('**/api/dang-nhap');
        await trang.route('**/api/dang-nhap', async tuyen => {
            await new Promise(tiepTuc => setTimeout(tiepTuc, 600));
            try {
                await tuyen.continue();
            } catch {
                // Điều hướng đã hủy yêu cầu đang chờ trong trường hợp kiểm tra này.
            }
        });
        await nhapTaiKhoan('KHACH_HANG');
        await trang.evaluate(() => { location.hash = 'menu'; });
        await trang.waitForURL('**/#menu');
        await trang.waitForTimeout(900);
        assert.match(trang.url(), /#menu$/);
        assert.equal(await trang.locator('[data-action="customer-logout"]').count(), 0);
        soTruongHopDat++;

        assert.deepEqual(loiJavaScript, [], 'Không có lỗi JavaScript trong UC-01.');
        console.log(`ĐẠT: ${soTruongHopDat} trường hợp đăng nhập Web (375 px, API thật).`);
    } finally {
        await trinhDuyet?.close();
        preview?.kill();
    }
}

chay().catch(loi => {
    console.error('KHÔNG ĐẠT: ' + loi.name);
    if (loi.name === 'AssertionError' && loi.message.startsWith('Thông báo form:')) {
        console.error(loi.message);
    }
    console.error(loi.stack?.split('\n').filter(dong => /^\s+at /.test(dong)).slice(0, 2).join('\n'));
    process.exitCode = 1;
});
