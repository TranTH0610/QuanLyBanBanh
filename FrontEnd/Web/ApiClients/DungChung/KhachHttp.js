const diaChiApi = globalThis.document?.querySelector('meta[name="dia-chi-api"]')?.content
    || 'http://127.0.0.1:5080';

/** Gửi JSON dùng chung; mặc định POST, cho phép GET/PUT và mã truy cập khi UC có bảo vệ. */
export async function guiJson(duongDan, duLieu, tinHieuHuy, tuyChon = {}) {
    const tieuDe = {};
    if (duLieu !== undefined) {
        tieuDe['Content-Type'] = 'application/json';
    }

    if (tuyChon.maTruyCap) {
        tieuDe.Authorization = 'Bearer ' + tuyChon.maTruyCap;
    }

    try {
        return await fetch(new URL(duongDan, diaChiApi), {
            method: tuyChon.phuongThuc || 'POST',
            headers: tieuDe,
            body: JSON.stringify(duLieu),
            signal: tinHieuHuy,
            cache: 'no-store'
        });
    } catch (loi) {
        // Yêu cầu bị hủy cần được UC phân biệt với lỗi mất kết nối.
        if (tinHieuHuy?.aborted) {
            throw loi;
        }

        throw new Error('Không kết nối được máy chủ. Vui lòng thử lại.');
    }
}
