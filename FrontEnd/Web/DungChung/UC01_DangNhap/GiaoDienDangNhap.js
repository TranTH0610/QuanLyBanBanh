import { field, icon } from '../components.js';
import { image } from '../store.js';

/** Dựng form UC-01 dùng chung, giữ nhãn và bố cục hồng–trắng hiện có. */
export function hienThiDangNhap(vaiTro = 'customer') {
    const tenVaiTro = { staff: 'nhân viên cửa hàng', driver: 'người giao hàng' }[vaiTro];

    return `
        <div class="container">
            <section class="auth-layout">
                <div class="auth-image">
                    <img src="${image('celebration')}" alt="Bánh kem trắng dành cho ngày đặc biệt"
                         width="500" height="650">
                </div>
                <div class="auth-content">
                    <p class="eyebrow">Chào bạn, Lò đây</p>
                    <h1>${tenVaiTro ? 'Đăng nhập ' + tenVaiTro : 'Mừng bạn ghé Lò Vi Sóng'}</h1>
                    <p class="muted">Đăng nhập để tiếp tục câu chuyện ngọt ngào.</p>
                    <form data-form="login">
                        ${tenVaiTro ? `<p class="notice">Đăng nhập ${tenVaiTro}</p>` : ''}
                        ${field('Tên đăng nhập', 'username', '', {
                            required: true, max: 50, autocomplete: 'username'
                        })}
                        ${field('Mật khẩu', 'password', '', {
                            required: true, type: 'password', autocomplete: 'current-password'
                        })}
                        <button class="btn full" type="submit">Đăng nhập ${icon('arrow')}</button>
                        <p data-dang-nhap-status role="status" aria-live="polite"></p>
                    </form>
                    ${!tenVaiTro ? `<p class="center" style="font-size:12px;margin-top:22px">
                        Lần đầu ghé Lò? <a class="text-link" href="#register">Tạo tài khoản</a>
                    </p>` : ''}
                    <p class="notice">Dùng tài khoản đã được cấp. Quản lý đăng nhập trên ứng dụng Windows Forms.</p>
                </div>
            </section>
        </div>`;
}
