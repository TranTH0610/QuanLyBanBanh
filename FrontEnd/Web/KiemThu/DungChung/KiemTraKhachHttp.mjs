import assert from 'node:assert/strict';
import test from 'node:test';
import { guiJson } from '../../ApiClients/DungChung/KhachHttp.js';
import { guiDangNhap } from '../../ApiClients/DungChung/UC01_DangNhap/KhachDangNhap.js';
import { guiDangKy } from '../../ApiClients/KhachHang/UC02_DangKy/KhachDangKy.js';

/** Giả lập phản hồi HTTP để kiểm tra đúng phần gom dùng chung, không cần chạy SQL Server. */
function giaLapPhanHoi(kiemTra, noiDung, maHttp = 200) {
    return kiemTra.mock.method(globalThis, 'fetch', async () => new Response(
        JSON.stringify(noiDung),
        { status: maHttp, headers: { 'Content-Type': 'application/json' } }
    ));
}

// Giữ nguyên mã lỗi HTTP để từng UC quyết định thông báo nghiệp vụ.
test('Hàm chung gửi POST JSON và giữ nguyên phản hồi HTTP', async kiemTra => {
    const giaLap = giaLapPhanHoi(kiemTra, { title: 'Trùng dữ liệu' }, 409);
    const tinHieu = new AbortController().signal;
    const duLieu = { tenDangNhap: 'tai_khoan_thu' };
    const phanHoi = await guiJson('/api/dang-ky', duLieu, tinHieu);
    const [diaChi, tuyChon] = giaLap.mock.calls[0].arguments;

    assert.equal(diaChi.pathname, '/api/dang-ky');
    assert.equal(tuyChon.method, 'POST');
    assert.equal(tuyChon.headers['Content-Type'], 'application/json');
    assert.deepEqual(JSON.parse(tuyChon.body), duLieu);
    assert.equal(tuyChon.signal, tinHieu);
    assert.equal(tuyChon.cache, 'no-store');
    assert.equal(phanHoi.status, 409);
});

// Lỗi mạng được dịch một lần tại khách HTTP chung.
test('Hàm chung báo lỗi kết nối dễ hiểu', async kiemTra => {
    kiemTra.mock.method(globalThis, 'fetch', async () => {
        throw new TypeError('Lỗi mạng giả lập');
    });

    await assert.rejects(guiJson('/api/dang-nhap', {}), /Không kết nối được máy chủ/);
});

// Giữ nguyên lỗi hủy để form tiếp tục xử lý đổi trang hoặc quá thời gian chờ.
test('Hàm chung không đổi lỗi hủy thành lỗi kết nối', async kiemTra => {
    const boHuy = new AbortController();
    boHuy.abort();
    const loiHuy = new DOMException('Đã hủy', 'AbortError');
    kiemTra.mock.method(globalThis, 'fetch', async () => {
        throw loiHuy;
    });

    await assert.rejects(guiJson('/api/dang-nhap', {}, boHuy.signal), loi => loi === loiHuy);
});

// UC-01 vẫn chỉ gửi hai trường và giữ nguyên khoảng trắng mật khẩu.
test('UC-01 dùng hàm chung và đọc kết quả thành công', async kiemTra => {
    const phien = { maTaiKhoan: 1, vaiTro: 'KHACH_HANG' };
    const giaLap = giaLapPhanHoi(kiemTra, phien);
    assert.deepEqual(await guiDangNhap('tai_khoan_thu', 'mat_khau_thu '), phien);
    const [diaChi, tuyChon] = giaLap.mock.calls[0].arguments;
    assert.equal(diaChi.pathname, '/api/dang-nhap');
    assert.deepEqual(JSON.parse(tuyChon.body), {
        tenDangNhap: 'tai_khoan_thu', matKhau: 'mat_khau_thu '
    });
});

test('UC-01 giữ thông báo sai thông tin đăng nhập', async kiemTra => {
    giaLapPhanHoi(kiemTra, {}, 401);
    await assert.rejects(guiDangNhap('tai_khoan_thu', 'mat_khau_thu'), /không đúng/);
});

test('UC-01 giữ thông báo khi phản hồi JSON hỏng', async kiemTra => {
    kiemTra.mock.method(globalThis, 'fetch', async () => new Response('khong_phai_json'));
    await assert.rejects(guiDangNhap('tai_khoan_thu', 'mat_khau_thu'), /Phản hồi đăng nhập không hợp lệ/);
});

test('UC-02 dùng hàm chung và đọc kết quả HTTP 201', async kiemTra => {
    const ketQua = { maTaiKhoan: 1, maKhachHang: 2 };
    const giaLap = giaLapPhanHoi(kiemTra, ketQua, 201);
    const yeuCau = { tenDangNhap: 'tai_khoan_thu', email: null };
    assert.deepEqual(await guiDangKy(yeuCau), ketQua);
    const [diaChi, tuyChon] = giaLap.mock.calls[0].arguments;
    assert.equal(diaChi.pathname, '/api/dang-ky');
    assert.deepEqual(JSON.parse(tuyChon.body), yeuCau);
});

test('UC-02 giữ thông báo trùng dữ liệu', async kiemTra => {
    giaLapPhanHoi(kiemTra, { title: 'Số điện thoại đã được sử dụng.' }, 409);
    await assert.rejects(guiDangKy({}), /Số điện thoại đã được sử dụng/);
});

test('UC-02 giữ thông báo kiểm tra đầu vào', async kiemTra => {
    giaLapPhanHoi(kiemTra, { errors: { HoTen: ['Vui lòng nhập họ tên.'] } }, 400);
    await assert.rejects(guiDangKy({}), /Vui lòng nhập họ tên/);
});

test('GET hồ sơ gửi mã truy cập và không gửi body JSON', async kiemTra => {
    const giaLap = giaLapPhanHoi(kiemTra, { hoTen: 'Khách kiểm tra' });
    await guiJson('/api/khach-hang/thong-tin-ca-nhan', undefined, undefined, {
        phuongThuc: 'GET', maTruyCap: 'ma_truy_cap_gia_lap'
    });
    const [, tuyChon] = giaLap.mock.calls[0].arguments;
    assert.equal(tuyChon.method, 'GET');
    assert.equal(tuyChon.body, undefined);
    assert.equal(tuyChon.headers.Authorization, 'Bearer ma_truy_cap_gia_lap');
    assert.equal(tuyChon.headers['Content-Type'], undefined);
});

test('PUT hồ sơ dùng JSON và mã truy cập trong cùng yêu cầu', async kiemTra => {
    const giaLap = giaLapPhanHoi(kiemTra, {});
    await guiJson('/api/khach-hang/thong-tin-ca-nhan', { hoTen: 'Khách mới' }, undefined, {
        phuongThuc: 'PUT', maTruyCap: 'ma_truy_cap_gia_lap'
    });
    const [, tuyChon] = giaLap.mock.calls[0].arguments;
    assert.equal(tuyChon.method, 'PUT');
    assert.equal(tuyChon.headers.Authorization, 'Bearer ma_truy_cap_gia_lap');
    assert.deepEqual(JSON.parse(tuyChon.body), { hoTen: 'Khách mới' });
});
