const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');

/** Dùng máy chủ đang có hoặc mở preview riêng để kiểm tra form UC-02. */
async function moPreview() {
    try {
        if ((await fetch('http://127.0.0.1:4173/Web/')).ok) {
            return null;
        }
    } catch {
        // Máy chủ chưa mở, tạo tiến trình riêng và chỉ dừng tiến trình đó khi xong.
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
            // Chờ ngắn để máy chủ khởi động.
        }
    }

    preview.kill();
    throw new Error('Không mở được preview UC-02.');
}

/** Chỉ kiểm tra form đăng ký thật, không chạy lại các luồng mua hàng hay Windows Forms. */
async function chay() {
    const { chromium } = require(process.env.LOVISONG_PLAYWRIGHT || 'playwright');
    const tienTo = process.env.LOVISONG_KIEM_THU_TIEN_TO;
    const matKhau = process.env.LOVISONG_KIEM_THU_MAT_KHAU;
    const dienThoai = process.env.LOVISONG_KIEM_THU_DIEN_THOAI;
    const diaChiApi = process.env.LOVISONG_API_URL;
    assert.ok(tienTo && matKhau && dienThoai && diaChiApi, 'Thiếu cấu hình kiểm tra tạm.');

    const preview = await moPreview();
    let trinhDuyet;
    let soTruongHopDat = 0;
    let soTaiKhoan = 0;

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

        /** Tạo dữ liệu giả duy nhất, được bộ kiểm tra phía BackEnd dọn sau lần chạy. */
        function taoDuLieu() {
            const soThuTu = ++soTaiKhoan;
            return {
                hoTen: 'Khách kiểm tra Web',
                tenDangNhap: tienTo + 'web' + soThuTu,
                soDienThoai: String(Number(dienThoai) + soThuTu).padStart(10, '0'),
                matKhau,
                xacNhanMatKhau: matKhau,
                email: ''
            };
        }

        /** Điền lại form từ dữ liệu của một trường hợp, không dùng thông tin người thật. */
        async function dienForm(duLieu) {
            await trang.goto('http://127.0.0.1:4173/Web/#register');
            await trang.locator('form[data-form="register"]').waitFor();
            for (const [ten, giaTri] of Object.entries(duLieu)) {
                await trang.locator(`[name="${ten}"]`).fill(giaTri);
            }
        }

        /** Gửi bằng nút thật để kiểm tra cả ràng buộc trình duyệt và JavaScript. */
        async function guiForm() {
            await trang.locator('form[data-form="register"] button[type="submit"]').click();
        }

        /** Kiểm tra lỗi tại form và việc bật lại nút sau phản hồi. */
        async function choLoi(noiDung) {
            await trang.getByRole('alert').filter({ hasText: noiDung }).waitFor();
            assert.equal(await trang.locator('form[data-form="register"] button').isEnabled(), true);
            soTruongHopDat++;
        }

        const matKhauSaiXacNhan = taoDuLieu();
        matKhauSaiXacNhan.xacNhanMatKhau = 'khong_khop';
        await dienForm(matKhauSaiXacNhan);
        await guiForm();
        await choLoi('không khớp');

        const matKhauNgan = taoDuLieu();
        matKhauNgan.matKhau = '123';
        matKhauNgan.xacNhanMatKhau = '123';
        await dienForm(matKhauNgan);
        await guiForm();
        await choLoi('8 ký tự');

        const hopLe = taoDuLieu();
        hopLe.email = tienTo + '@example.test';
        await dienForm(hopLe);
        await guiForm();
        await trang.waitForURL('**/#login');
        assert.match(await trang.locator('#toast').innerText(), /Đăng ký thành công/);
        assert.equal(await trang.locator('[data-action="customer-logout"]').count(), 0);
        soTruongHopDat++;

        const khongEmail = taoDuLieu();
        await dienForm(khongEmail);
        await guiForm();
        await trang.waitForURL('**/#login');
        soTruongHopDat++;

        for (const [truong, giaTri] of [
            ['tenDangNhap', hopLe.tenDangNhap],
            ['soDienThoai', hopLe.soDienThoai],
            ['email', hopLe.email]
        ]) {
            const duLieu = taoDuLieu();
            duLieu[truong] = giaTri;
            await dienForm(duLieu);
            await guiForm();
            await choLoi('đã được sử dụng');
            assert.equal(await trang.locator('[name="hoTen"]').inputValue(), duLieu.hoTen);
            assert.equal(await trang.locator('[name="matKhau"]').inputValue(), matKhau);
        }

        await trang.route('**/api/dang-ky', tuyen => tuyen.abort('failed'));
        await dienForm(taoDuLieu());
        await guiForm();
        await choLoi('Không kết nối');
        await trang.unroute('**/api/dang-ky');

        let soYeuCau = 0;
        await trang.route('**/api/dang-ky', async tuyen => {
            soYeuCau++;
            await new Promise(tiepTuc => setTimeout(tiepTuc, 400));
            await tuyen.continue();
        });
        await dienForm(hopLe);
        await guiForm();
        await trang.locator('form[data-form="register"]').evaluate(form => {
            form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
        });
        await choLoi('đã được sử dụng');
        assert.equal(soYeuCau, 1, 'Không được gửi lặp trong lúc chờ.');

        const luuTru = await trang.evaluate(() => JSON.stringify({ ...localStorage, ...sessionStorage }));
        assert.ok(!luuTru.includes(matKhau));
        assert.equal(await trang.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
        assert.deepEqual(loiJavaScript, []);
        console.log(`ĐẠT: ${soTruongHopDat} trường hợp Web UC-02 tại 375 px (API thật).`);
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
