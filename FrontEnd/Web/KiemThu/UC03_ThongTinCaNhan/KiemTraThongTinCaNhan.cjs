const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');

/** Mở preview nếu cần và chỉ trả tiến trình do lần kiểm tra này tạo để dọn sau. */
async function moPreview() {
    try {
        if ((await fetch('http://127.0.0.1:4173/Web/')).ok) {
            return null;
        }
    } catch {
        // Chưa có máy chủ preview trên cổng phát triển.
    }

    const preview = spawn(process.execPath, ['FrontEnd/preview.mjs'], {
        windowsHide: true, stdio: 'ignore'
    });
    for (let lanCho = 0; lanCho < 40; lanCho++) {
        await new Promise(tiepTuc => setTimeout(tiepTuc, 100));
        try {
            if ((await fetch('http://127.0.0.1:4173/Web/')).ok) {
                return preview;
            }
        } catch {
            // Chờ ngắn trong giới hạn khởi động máy chủ kiểm tra.
        }
    }

    preview.kill();
    throw new Error('Không mở được preview UC-03.');
}

/** Kiểm tra riêng màn hình hồ sơ UC-03 qua trình duyệt và API thật với hai khách tạm. */
async function chay() {
    const { chromium } = require(process.env.LOVISONG_PLAYWRIGHT || 'playwright');
    const tenA = process.env.LOVISONG_KIEM_THU_TEN_A;
    const tenB = process.env.LOVISONG_KIEM_THU_TEN_B;
    const matKhau = process.env.LOVISONG_KIEM_THU_MAT_KHAU;
    const dienThoaiA = process.env.LOVISONG_KIEM_THU_DIEN_THOAI_A;
    const dienThoaiB = process.env.LOVISONG_KIEM_THU_DIEN_THOAI_B;
    assert.ok(tenA && tenB && matKhau && dienThoaiA && dienThoaiB);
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
        }, process.env.LOVISONG_API_URL);

        /** Đăng nhập tài khoản tạm qua form thật, không đưa mật khẩu vào log. */
        async function dangNhap(tenDangNhap) {
            await trang.goto('http://127.0.0.1:4173/Web/#login?next=profile');
            await trang.locator('[name="username"]').fill(tenDangNhap);
            await trang.locator('[name="password"]').fill(matKhau);
            await trang.locator('form[data-form="login"] button[type="submit"]').click();
            await trang.waitForURL('**/#profile');
            await trang.locator('form[data-form="profile"]').waitFor();
        }

        /** Rời rồi quay lại hồ sơ để xác minh dữ liệu thật được đọc lại từ API. */
        async function taiLaiHoSo() {
            await trang.evaluate(() => { location.hash = 'menu'; });
            await trang.waitForURL('**/#menu');
            await trang.evaluate(() => { location.hash = 'profile'; });
            await trang.locator('form[data-form="profile"]').waitFor();
        }

        /** Đợi form lưu thành công và thông báo tại giao diện. */
        async function choLuuThanhCong() {
            await trang.locator('#toast').filter({ hasText: 'Đã lưu thông tin của bạn.' }).waitFor();
            await trang.locator('form[data-form="profile"] button[type="submit"]:enabled').waitFor();
        }

        /** Thêm địa chỉ qua hộp thoại thật và chờ danh sách thay đổi. */
        async function themDiaChi(noiDung, soLuongMongDoi) {
            await trang.getByRole('button', { name: 'Thêm địa chỉ', exact: true }).click();
            await trang.locator('[name="diaChiDayDu"]').fill(noiDung);
            await trang.getByRole('button', { name: 'Lưu địa chỉ', exact: true }).click();
            await trang.waitForFunction(soLuong =>
                document.querySelectorAll('[data-ma-dia-chi]').length === soLuong, soLuongMongDoi);
        }

        await dangNhap(tenA);
        assert.equal(await trang.locator('[name="hoTen"]').inputValue(), 'Khách kiểm tra A');
        assert.equal(await trang.locator('[name="soDienThoai"]').inputValue(), dienThoaiA);
        assert.equal(await trang.getByText('Bạn chưa lưu địa chỉ giao hàng nào.').count(), 1);
        assert.ok(!(await trang.locator('[data-noi-dung-ho-so]').innerText()).includes('Nguyễn An Nhiên'));
        soTruongHopDat++;

        await trang.locator('[name="hoTen"]').fill('Khách A đã cập nhật');
        await trang.locator('[name="email"]').fill(tenA + '@example.test');
        await trang.locator('form[data-form="profile"] button[type="submit"]').click();
        await choLuuThanhCong();
        await taiLaiHoSo();
        assert.equal(await trang.locator('[name="hoTen"]').inputValue(), 'Khách A đã cập nhật');
        assert.equal(await trang.locator('[name="email"]').inputValue(), tenA + '@example.test');
        soTruongHopDat++;

        await trang.locator('[name="soDienThoai"]').fill(dienThoaiB);
        await trang.locator('form[data-form="profile"] button[type="submit"]').click();
        await trang.getByRole('alert').filter({ hasText: 'đã được sử dụng' }).waitFor();
        assert.equal(await trang.locator('[name="soDienThoai"]').inputValue(), dienThoaiB);
        await taiLaiHoSo();
        assert.equal(await trang.locator('[name="soDienThoai"]').inputValue(), dienThoaiA);
        soTruongHopDat++;

        await themDiaChi('Địa chỉ Web thứ nhất', 1);
        assert.equal(await trang.locator('[data-ma-dia-chi] .pill').innerText(), 'Mặc định');
        soTruongHopDat++;
        await themDiaChi('Địa chỉ Web thứ hai', 2);
        assert.equal(await trang.locator('[data-ma-dia-chi] .pill').count(), 1);
        soTruongHopDat++;

        await trang.locator('[data-ma-dia-chi]').filter({ hasText: 'Địa chỉ Web thứ hai' })
            .getByRole('button', { name: 'Chỉnh sửa' }).click();
        await trang.locator('[name="hoTen"]').fill('Khách A lưu chung hồ sơ');
        await trang.locator('[name="diaChiDayDuHoSo"]').fill('Địa chỉ Web thứ hai đã sửa');
        await trang.locator('[name="datLamMacDinhHoSo"]').check();
        const yeuCauChung = trang.waitForRequest(yeuCau => yeuCau.method() === 'PUT'
            && new URL(yeuCau.url()).pathname === '/api/khach-hang/thong-tin-ca-nhan');
        await trang.getByRole('button', { name: 'Lưu hồ sơ và địa chỉ', exact: true }).click();
        const noiDungChung = (await yeuCauChung).postDataJSON();
        assert.equal(noiDungChung.hoTen, 'Khách A lưu chung hồ sơ');
        assert.equal(noiDungChung.diaChi.diaChiDayDu, 'Địa chỉ Web thứ hai đã sửa');
        await trang.locator('[data-ma-dia-chi]').filter({ hasText: 'Địa chỉ Web thứ hai đã sửa' })
            .getByText('Mặc định', { exact: true }).waitFor();
        assert.equal(await trang.locator('[data-ma-dia-chi] .pill').count(), 1);
        await taiLaiHoSo();
        assert.equal(await trang.locator('[name="hoTen"]').inputValue(), 'Khách A lưu chung hồ sơ');
        assert.equal(await trang.locator('[name="diaChiDayDuHoSo"]').inputValue(), 'Địa chỉ Web thứ hai đã sửa');
        soTruongHopDat++;

        await trang.getByRole('button', { name: 'Thêm địa chỉ', exact: true }).click();
        await trang.getByRole('button', { name: 'Lưu địa chỉ', exact: true }).click();
        assert.equal(await trang.locator('[name="diaChiDayDu"]').evaluate(oNhap => oNhap.validity.valueMissing), true);
        assert.equal(await trang.locator('[data-ma-dia-chi]').count(), 2);
        await trang.getByRole('button', { name: 'Hủy', exact: true }).click();
        soTruongHopDat++;

        const tuyenHoSo = '**/api/khach-hang/thong-tin-ca-nhan';
        await trang.route(tuyenHoSo, tuyen => tuyen.abort('failed'));
        await taiLaiHoSoLoi();
        await trang.getByRole('alert').filter({ hasText: 'Không kết nối' }).waitFor();
        await trang.unroute(tuyenHoSo);
        await trang.getByRole('button', { name: 'Thử lại', exact: true }).click();
        await trang.locator('form[data-form="profile"]').waitFor();
        soTruongHopDat++;

        let soYeuCauLuu = 0;
        await trang.route(tuyenHoSo, async tuyen => {
            if (tuyen.request().method() === 'PUT') {
                soYeuCauLuu++;
                await new Promise(tiepTuc => setTimeout(tiepTuc, 400));
            }
            await tuyen.continue();
        });
        await trang.locator('form[data-form="profile"] button[type="submit"]').click();
        await trang.locator('form[data-form="profile"]').evaluate(form => {
            form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
        });
        await choLuuThanhCong();
        assert.equal(soYeuCauLuu, 1);
        await trang.unroute(tuyenHoSo);
        soTruongHopDat++;

        for (const chieuRong of [375, 1440]) {
            await trang.setViewportSize({ width: chieuRong, height: 900 });
            assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
        }
        soTruongHopDat++;

        await trang.route(tuyenHoSo, tuyen => tuyen.fulfill({ status: 401 }));
        await taiLaiHoSoLoi();
        await trang.waitForURL('**/#login');
        assert.equal(await trang.locator('form[data-form="profile"]').count(), 0);
        assert.equal(await trang.locator('[data-action="customer-logout"]').count(), 0);
        await trang.unroute(tuyenHoSo);
        soTruongHopDat++;

        await dangNhap(tenB);
        assert.equal(await trang.locator('[name="hoTen"]').inputValue(), 'Khách kiểm tra B');
        assert.equal(await trang.locator('[data-ma-dia-chi]').count(), 0);
        assert.ok(!(await trang.locator('[data-noi-dung-ho-so]').innerText()).includes('Khách A đã cập nhật'));
        soTruongHopDat++;

        assert.deepEqual(loiJavaScript, []);
        console.log(`ĐẠT: ${soTruongHopDat} trường hợp Web UC-03 (API thật, 375/1440 px).`);

        /** Quay lại hồ sơ mà không chờ form để kiểm tra lỗi tải và phiên hết hạn. */
        async function taiLaiHoSoLoi() {
            await trang.evaluate(() => { location.hash = 'menu'; });
            await trang.waitForURL('**/#menu');
            await trang.evaluate(() => { location.hash = 'profile'; });
        }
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
