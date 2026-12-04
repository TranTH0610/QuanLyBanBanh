const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
const http = require('node:http');
const { spawn } = require('node:child_process');
const { once } = require('node:events');

const thuMucGoc = path.resolve('FrontEnd');
const thuMucAnh = path.resolve('FrontEnd/obj/KiemTraThaoTacNhanh');
const cacDon = new Map([[1, 'CHO_XAC_NHAN'], [2, 'DA_XAC_NHAN'], [3, 'DANG_LAM'], [4, 'HOAN_THANH'], [5, 'GIAO_THAT_BAI']]);
const cacLenhGhi = [];
let loiKeTiep;

/** Dữ liệu HTTP thử đúng cấu trúc DTO; không truy cập database hoặc tài khoản thật. */
function thongTinDon(ma) {
    return {
        donHang: { maDonHang: ma, maDon: 'LVS' + ma, trangThaiDon: cacDon.get(ma), nguoiNhan: 'Khách <b>thử</b>',
            soDienThoaiNhan: '0901234567', diaChiGiaoLucDat: 'Địa chỉ thử', ghiChu: '', tongCOD: 310000,
            phiGiaoHang: 25000, thoiDiemTao: new Date().toISOString(),
            cacMuc: [{ maBanh: 1, tenBanh: 'Bánh dâu', soLuong: 1, thanhTien: 285000 }] },
        tongLuongDangGiu: { 1: 3 }, cacLanGiao: [], lichSu: []
    };
}

/** Phục vụ mã Web thật và mô phỏng phản hồi API riêng cho các luồng đang sửa. */
async function xuLyHttp(req, res) {
    const url = new URL(req.url, 'http://127.0.0.1');
    if (url.pathname.startsWith('/api/nhan-vien/don-hang')) {
        res.setHeader('Content-Type', 'application/json');
        const duoi = url.pathname.slice('/api/nhan-vien/don-hang'.length);
        if (req.method === 'GET') {
            if (duoi === '/nguoi-giao') return res.end(JSON.stringify([{ maNhanVien: 7, hoTen: 'Người giao thử' }]));
            if (/^\/\d+$/.test(duoi)) return res.end(JSON.stringify(thongTinDon(Number(duoi.slice(1)))));
            const trangThai = url.searchParams.get('trangThai');
            const tuKhoa = url.searchParams.get('tuKhoa') || '';
            return res.end(JSON.stringify([...cacDon.keys()].map(thongTinDon).filter(muc =>
                (!trangThai || muc.donHang.trangThaiDon === trangThai) && muc.donHang.maDon.includes(tuKhoa))));
        }
        let noiDung = '';
        for await (const phan of req) noiDung += phan;
        const [, maChuoi, thaoTac] = duoi.split('/');
        const ma = Number(maChuoi);
        const duLieu = noiDung ? JSON.parse(noiDung) : null;
        cacLenhGhi.push({ ma, thaoTac, duLieu });
        if (loiKeTiep) {
            const loi = loiKeTiep;
            loiKeTiep = null;
            if (loi === 'MAT_PHAN_HOI') {
                cacDon.set(ma, 'DA_XAC_NHAN');
                // Mất kết nối sau khi nhận header, trước khi nhận xong nội dung JSON.
                res.writeHead(200, { 'Content-Length': '1000' });
                res.write('{');
                setTimeout(() => res.destroy(), 30);
                return;
            }
            if (loi === 409) cacDon.set(ma, 'DANG_GIAO');
            res.statusCode = loi;
            return res.end(JSON.stringify({ title: 'Lỗi thử ' + loi }));
        }
        const moi = thaoTac === 'quyet-dinh' ? 'DA_XAC_NHAN' : thaoTac === 'chuan-bi' ? 'DANG_LAM' : 'DANG_GIAO';
        cacDon.set(ma, moi);
        res.statusCode = 204;
        return res.end();
    }
    const tep = path.resolve(thuMucGoc, '.' + decodeURIComponent(url.pathname));
    if (!tep.startsWith(thuMucGoc + path.sep)) { res.statusCode = 403; return res.end(); }
    let noiDung = await fs.readFile(tep);
    if (url.pathname === '/Web/NhanVien/TrangNhanVien.html') {
        noiDung = Buffer.from(noiDung.toString().replace('http://127.0.0.1:5080', `http://127.0.0.1:${mayChu.address().port}`)
            .replace('<script type="module" src="../DungChung/app.js"></script>', `<script type="module">
                import { nhanPhienDangNhap } from '/Web/DungChung/UC01_DangNhap/PhienDangNhap.js';
                nhanPhienDangNhap({ maTaiKhoan: 1, tenDangNhap: 'NhanVienThu', vaiTro: 'NHAN_VIEN',
                    maTruyCap: 'token-chi-dung-kiem-tra', hetHanLuc: new Date(Date.now()+600000).toISOString() });
                location.hash = 'staff/orders';
                await import('/Web/DungChung/app.js');
            </script>`));
    }
    res.setHeader('Content-Type', ({ '.html': 'text/html; charset=utf-8', '.js': 'text/javascript; charset=utf-8',
        '.css': 'text/css; charset=utf-8', '.woff2': 'font/woff2', '.jpg': 'image/jpeg' })[path.extname(tep)] || 'application/octet-stream');
    res.end(noiDung);
}

const mayChu = http.createServer((req, res) => xuLyHttp(req, res).catch(() => { res.statusCode = 404; res.end(); }));

/** Mở Edge headless và kết nối CDP bằng WebSocket có sẵn trong Node, không cài thêm thư viện. */
async function moTrinhDuyet() {
    const hoSo = path.join(thuMucAnh, 'HoSo-' + Date.now());
    await fs.mkdir(hoSo, { recursive: true });
    const tienTrinh = spawn(process.env.LOVISONG_BROWSER || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
        ['--headless', '--disable-gpu', '--no-first-run', '--disable-extensions', '--disable-background-networking',
            '--remote-debugging-port=0', '--user-data-dir=' + hoSo, 'about:blank'], { windowsHide: true, stdio: 'ignore' });
    let cong;
    for (let lan = 0; lan < 150; lan++) {
        try { cong = Number((await fs.readFile(path.join(hoSo, 'DevToolsActivePort'), 'utf8')).split('\n')[0]); break; }
        catch { await new Promise(tiepTuc => setTimeout(tiepTuc, 50)); }
    }
    if (!cong) { tienTrinh.kill(); throw Error('Không mở được Edge để kiểm tra.'); }
    const cacTab = await (await fetch(`http://127.0.0.1:${cong}/json/list`)).json();
    const ketNoi = new WebSocket(cacTab.find(tab => tab.type === 'page').webSocketDebuggerUrl);
    await once(ketNoi, 'open');
    const cacYeuCau = new Map();
    let ma = 0;
    ketNoi.addEventListener('message', suKien => {
        const duLieu = JSON.parse(suKien.data);
        const cho = cacYeuCau.get(duLieu.id);
        if (cho) {
            cacYeuCau.delete(duLieu.id);
            if (duLieu.error) cho.reject(Error(duLieu.error.message));
            else cho.resolve(duLieu.result);
        }
    });
    /** Gửi một lệnh CDP và ghép đúng phản hồi theo mã yêu cầu. */
    function lenh(method, params = {}) {
        return new Promise((resolve, reject) => {
            const id = ++ma;
            cacYeuCau.set(id, { resolve, reject });
            ketNoi.send(JSON.stringify({ id, method, params }));
        });
    }
    /** Chạy thao tác trong trang thử, trả lỗi rõ ràng nếu DOM không đúng mong đợi. */
    async function trongTrang(expression) {
        const result = await lenh('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
        if (result.exceptionDetails) throw Error(result.exceptionDetails.exception?.description || result.exceptionDetails.text);
        return result.result.value;
    }
    return { lenh, trongTrang, dong: async () => { await lenh('Browser.close').catch(() => {}); ketNoi.close(); tienTrinh.kill(); } };
}

/** Chỉ kiểm tra thao tác nhanh, bàn giao bắt buộc xác nhận và cập nhật dòng bị ảnh hưởng. */
async function chay() {
    mayChu.listen(0, '127.0.0.1');
    await once(mayChu, 'listening');
    let browser;
    try {
        browser = await moTrinhDuyet();
        await browser.lenh('Emulation.setDeviceMetricsOverride', { width: 1440, height: 1000, deviceScaleFactor: 1, mobile: false });
        await browser.lenh('Page.navigate', { url: `http://127.0.0.1:${mayChu.address().port}/Web/NhanVien/TrangNhanVien.html` });
        await browser.trongTrang(`(async () => {
            window.cho = async dieuKien => { for(let lan=0;lan<200;lan++){if(dieuKien())return;await new Promise(r=>setTimeout(r,25));}throw Error('Hết thời gian chờ DOM'); };
            window.baoDam = (dung, noiDung) => { if(!dung) throw Error(noiDung); };
            window.dong = ma => document.querySelector('[data-hang-don-13="'+ma+'"]');
            window.nhanh = ma => dong(ma)?.querySelector('[data-xu-ly-nhanh-13]');
            await cho(()=>dong(1) && !nhanh(1).disabled);
            baoDam(document.querySelector('#trang-thai-don-13').value==='DANG_XU_LY','Chưa mặc định đơn đang xử lý');
            baoDam(document.querySelectorAll('[data-hang-don-13]').length===3,'Danh sách nhóm sai');
            baoDam(nhanh(1).textContent==='Xác nhận đơn' && nhanh(2).textContent==='Bắt đầu chuẩn bị' && nhanh(3).textContent==='Phân công & bàn giao','Nút không đúng bước');
            window.dongKhac = dong(2);
            const nut = nhanh(1); nut.click(); nut.click();
            await cho(()=>nhanh(1)?.getAttribute('data-xu-ly-nhanh-13')==='chuan-bi' && !nhanh(1).disabled);
            baoDam(dong(2)===dongKhac,'Đã dựng lại dòng không liên quan');
            baoDam(!document.querySelector('#modal').open,'Xác nhận nhanh vẫn mở modal');
            nhanh(1).click();
            await cho(()=>nhanh(1)?.getAttribute('data-xu-ly-nhanh-13')==='ban-giao' && !nhanh(1).disabled);
            nhanh(1).click();
            await cho(()=>document.querySelector('#modal').open && document.querySelector('#xu-ly-don-13'));
            document.querySelector('#xu-ly-don-13').requestSubmit();
            baoDam(document.querySelector('#modal').open,'Đã bỏ qua chọn người giao/xác nhận');
            document.querySelector('#nguoi-giao-13').value='7';
            document.querySelector('[name="daBanGiao"]').checked=true;
            document.querySelector('#xu-ly-don-13').requestSubmit();
            await cho(()=>!document.querySelector('#modal').open && dong(1)?.textContent.includes('Đang giao') && !document.querySelector('#loc-don-13 button').disabled);
            baoDam(!nhanh(1) && dong(2)===dongKhac,'Đơn bàn giao bị mất hoặc dựng lại dòng khác');
            baoDam(document.querySelector('#trang-thai-don-13').value==='DANG_XU_LY','Bộ lọc bị đổi sau thao tác');
            baoDam(document.querySelector('#danh-sach-don-13').textContent.includes('Khách <b>thử</b>') && !document.querySelector('#danh-sach-don-13 b b'),'Chuỗi HTML không được escape');
        })()`);
        assert.equal(cacLenhGhi.length, 3, 'Gửi trùng hoặc bàn giao dù thiếu xác nhận');
        assert.deepEqual(cacLenhGhi.map(lenh => lenh.thaoTac), ['quyet-dinh', 'chuan-bi', 'ban-giao']);
        assert.equal(cacLenhGhi[2].duLieu.MaNguoiGiaoHang, 7);
        assert.equal(cacLenhGhi[2].duLieu.DaBanGiaoThucTe, true);
        cacDon.set(2, 'DANG_LAM');
        await browser.trongTrang(`(async()=>{
            nhanh(2).click();
            await cho(()=>nhanh(2)?.getAttribute('data-xu-ly-nhanh-13')==='ban-giao' && !nhanh(2).disabled);
            baoDam(document.querySelector('#thong-bao-don-13').textContent.includes('đổi trạng thái'),'Không báo dữ liệu cũ');
        })()`);

        assert.equal(cacLenhGhi.length, 3, 'Vẫn ghi khi trạng thái đã đổi trước thao tác');
        loiKeTiep = 409;
        await browser.trongTrang(`(async()=>{
            nhanh(2).click();
            await cho(()=>document.querySelector('#modal').open && document.querySelector('#xu-ly-don-13'));
            document.querySelector('#nguoi-giao-13').value='7';
            document.querySelector('[name="daBanGiao"]').checked=true;
            document.querySelector('#xu-ly-don-13').requestSubmit();
            await cho(()=>document.querySelector('#loi-xu-ly-don-13')?.textContent.includes('409') && dong(2)?.textContent.includes('Đang giao'));
            baoDam(document.querySelector('#xu-ly-don-13 [type="submit"]').disabled,'Lỗi 409 không chặn gửi lặp');
            document.querySelector('#modal [data-action="close-modal"]').click();
        })()`);

        loiKeTiep = 400;
        await browser.trongTrang(`(async()=>{
            nhanh(3).click();
            await cho(()=>document.querySelector('#modal').open && document.querySelector('#xu-ly-don-13'));
            document.querySelector('#nguoi-giao-13').value='7';
            document.querySelector('[name="daBanGiao"]').checked=true;
            document.querySelector('#xu-ly-don-13').requestSubmit();
            await cho(()=>document.querySelector('#loi-xu-ly-don-13')?.textContent.includes('400') && !document.querySelector('#xu-ly-don-13 [type="submit"]').disabled);
            baoDam(document.querySelector('#nguoi-giao-13').value==='7','Lỗi 400 làm mất dữ liệu form');
            document.querySelector('#modal [data-action="close-modal"]').click();
        })()`);

        for (const width of [375, 1440]) {
            await browser.lenh('Emulation.setDeviceMetricsOverride', { width, height: 1000, deviceScaleFactor: 1, mobile: false });
            assert.equal(await browser.trongTrang('document.documentElement.scrollWidth<=innerWidth'), true, 'Tràn ngang ' + width);
            const anh = await browser.lenh('Page.captureScreenshot');
            await fs.writeFile(path.join(thuMucAnh, 'ThaoTacNhanh-' + width + '.png'), Buffer.from(anh.data, 'base64'));
        }
        cacDon.set(6, 'CHO_XAC_NHAN');
        cacDon.set(7, 'CHO_XAC_NHAN');
        loiKeTiep = 'MAT_PHAN_HOI';
        await browser.trongTrang(`(async()=>{
            document.querySelector('#loc-don-13').requestSubmit();
            await cho(()=>nhanh(7) && !nhanh(7).disabled);
            nhanh(7).click();
            await cho(()=>nhanh(7)?.getAttribute('data-xu-ly-nhanh-13')==='chuan-bi' && !nhanh(7).disabled);
            baoDam(dong(7).textContent.includes('Đã xác nhận'),'Chưa đọc lại trạng thái thật khi phản hồi bị ngắt');
        })()`);
        assert.equal(cacLenhGhi.length, 6, 'Tự gửi lại POST sau khi mất phản hồi');
        await browser.trongTrang(`(async()=>{
            document.querySelector('#trang-thai-don-13').value='CHO_XAC_NHAN';
            document.querySelector('#loc-don-13').requestSubmit();
            await cho(()=>nhanh(6) && !nhanh(6).disabled);
            nhanh(6).click();
            await cho(()=>!dong(6) && !document.querySelector('#loc-don-13 button').disabled);
            baoDam(document.querySelector('#thong-bao-don-13').textContent.includes('Không có đơn'),'Lọc riêng trạng thái không còn chính xác');
            document.querySelector('[data-action="customer-logout"]').click();
            await cho(()=>document.querySelector('[data-form="login"]'));
            baoDam(!document.querySelector('#trang-quan-ly-don'),'Trang xử lý còn hiện sau đăng xuất');
        })()`);

        assert.equal(cacLenhGhi.length, 7, 'Có thao tác ghi ngoài những lần bấm đã kiểm tra');
        console.log('ĐẠT: nhóm đơn mặc định, nút từng dòng, xác nhận → chuẩn bị → bàn giao, giữ dòng/bộ lọc, chặn bấm lặp, dữ liệu cũ/409/400, phản hồi bị ngắt, hai kích thước, lọc riêng và đăng xuất.');
    } finally {
        await browser?.dong();
        mayChu.closeAllConnections();
        await new Promise(resolve => mayChu.close(resolve));
    }
}

chay().catch(loi => { console.error(loi.stack); process.exitCode = 1; });
