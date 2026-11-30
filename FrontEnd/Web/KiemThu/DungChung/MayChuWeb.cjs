const { spawn } = require('node:child_process');

/** Dùng preview có sẵn hoặc tạo tiến trình riêng; bên gọi chỉ dừng tiến trình được trả về. */
async function moPreview() {
    try {
        if ((await fetch('http://127.0.0.1:4173/Web/')).ok) {
            return null;
        }
    } catch {
        // Chưa có preview, mở máy chủ cục bộ cho kiểm tra giao diện.
    }

    const preview = spawn(process.execPath, ['FrontEnd/preview.mjs'], {
        windowsHide: true,
        stdio: 'ignore'
    });
    for (let lanCho = 0; lanCho < 40; lanCho++) {
        await new Promise(tiepTuc => setTimeout(tiepTuc, 100));
        try {
            if ((await fetch('http://127.0.0.1:4173/Web/')).ok) {
                return preview;
            }
        } catch {
            // Chờ cổng mở trong giới hạn bốn giây, không đổi cấu hình máy.
        }
    }

    preview.kill();
    throw new Error('Không mở được preview để kiểm tra giao diện.');
}

/** Nạp Playwright đã cài hoặc module được cấu hình cho máy hiện tại. */
function layPlaywright() {
    return require(process.env.LOVISONG_PLAYWRIGHT || 'playwright');
}

module.exports = { moPreview, layPlaywright };
