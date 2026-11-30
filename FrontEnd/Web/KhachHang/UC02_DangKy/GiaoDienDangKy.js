import { field, icon } from '../../DungChung/components.js';
import { image } from '../../DungChung/store.js';

/** Dựng form UC-02 với thông tin bắt buộc, xác nhận mật khẩu và email tùy chọn. */
export function hienThiDangKy() {
    return `
        <div class="container">
            <section class="auth-layout">
                <div class="auth-image">
                    <img src="${image('celebration')}" alt="Bánh kem trắng dành cho ngày đặc biệt"
                         width="500" height="650">
                </div>
                <div class="auth-content">
                    <p class="eyebrow">Chào bạn, Lò đây</p>
                    <h1>Thêm một người thương</h1>
                    <p class="muted">Tạo tài khoản khách hàng để bắt đầu cùng Lò.</p>
                    <form data-form="register">
                        ${field('Họ và tên', 'hoTen', '', { required: true, max: 100, autocomplete: 'name' })}
                        ${field('Số điện thoại', 'soDienThoai', '', {
                            required: true, type: 'tel', max: 15, pattern: '[+]?[0-9]{9,14}',
                            autocomplete: 'tel', hint: '9–14 chữ số, có thể bắt đầu bằng +.'
                        })}
                        ${field('Tên đăng nhập', 'tenDangNhap', '', {
                            required: true, max: 50, autocomplete: 'username'
                        })}
                        ${field('Mật khẩu', 'matKhau', '', {
                            required: true, type: 'password', autocomplete: 'new-password',
                            hint: 'Tối thiểu 8 ký tự.'
                        })}
                        ${field('Xác nhận mật khẩu', 'xacNhanMatKhau', '', {
                            required: true, type: 'password', autocomplete: 'new-password'
                        })}
                        ${field('Email (không bắt buộc)', 'email', '', {
                            type: 'email', max: 254, autocomplete: 'email'
                        })}
                        <button class="btn full" type="submit">Tạo tài khoản ${icon('arrow')}</button>
                        <p data-dang-ky-status role="status" aria-live="polite"></p>
                    </form>
                    <p class="center" style="font-size:12px;margin-top:22px">
                        Bạn đã có tài khoản? <a class="text-link" href="#login">Đăng nhập</a>
                    </p>
                </div>
            </section>
        </div>`;
}
