import { docDuLieuDon, guiXuLyDon } from '../../ApiClients/NhanVien/UC13_QuanLyDonHang/KhachQuanLyDon.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { modal, closeModal } from '../../DungChung/components.js';
import { hienThiDanhSachDon, hienThiChiTietDon, hienThiBieuMauDon } from './GiaoDienQuanLyDon.js';

let huyTrang;

/** Hủy phản hồi cũ khi đổi trang hoặc đăng xuất. */
export function huyXuLyQuanLyDon() {
    huyTrang?.abort();
    huyTrang = null;
}

/** Gắn các luồng UC-13 vào trang riêng của nhân viên, không dùng kho dữ liệu mẫu. */
export function taiTrangQuanLyDon() {
    huyXuLyQuanLyDon();
    const huy = new AbortController();
    huyTrang = huy;
    const phien = layPhienDangNhap();
    const trang = document.querySelector('#trang-quan-ly-don');
    const formLoc = trang.querySelector('#loc-don-13');
    const thongBao = trang.querySelector('#thong-bao-don-13');
    const danhSach = trang.querySelector('#danh-sach-don-13');
    let dangTai = false;
    let dangMo = false;

    /** Phản hồi chỉ được tác động đúng trang và phiên đã gửi yêu cầu. */
    function conHieuLuc() {
        return !huy.signal.aborted && trang.isConnected && layPhienDangNhap()?.maTruyCap === phien?.maTruyCap;
    }

    /** Tải danh sách thật theo bộ lọc; lỗi không được giữ bảng cũ. */
    async function taiDanhSach() {
        if (dangTai || !conHieuLuc()) return;
        dangTai = true;
        formLoc.querySelector('button').disabled = true;
        danhSach.innerHTML = '';
        thongBao.textContent = 'Đang tải đơn…';
        try {
            const cacDon = await docDuLieuDon('?' + new URLSearchParams({
                trangThai: formLoc.elements.trangThai.value, tuKhoa: formLoc.elements.tuKhoa.value.trim()
            }), huy.signal);
            if (!conHieuLuc()) return;
            thongBao.textContent = cacDon.length ? `${cacDon.length} đơn phù hợp` : 'Không có đơn phù hợp.';
            danhSach.innerHTML = hienThiDanhSachDon(cacDon);
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message + ' Bấm Tra cứu để thử lại.';
        } finally {
            dangTai = false;
            if (conHieuLuc()) formLoc.querySelector('button').disabled = false;
        }
    }

    formLoc.addEventListener('submit', suKien => {
        suKien.preventDefault();
        taiDanhSach();
    }, { signal: huy.signal });

    danhSach.addEventListener('click', async suKien => {
        const nut = suKien.target.closest('[data-don-13]');
        if (!nut || dangMo) return;
        dangMo = true;
        nut.disabled = true;
        try {
            const thongTin = await docDuLieuDon('/' + nut.getAttribute('data-don-13'), huy.signal);
            if (!conHieuLuc()) return;
            modal('Chi tiết đơn hàng', hienThiChiTietDon(thongTin));
            const khungThaoTac = document.querySelector('#thao-tac-don-13');
            khungThaoTac.addEventListener('click', async suKienMo => {
                const nutThaoTac = suKienMo.target.closest('[data-thao-tac-don-13]');
                if (!nutThaoTac || nutThaoTac.disabled) return;
                nutThaoTac.disabled = true;
                try {
                    const loai = nutThaoTac.getAttribute('data-thao-tac-don-13');
                    // Đọc lại trước biểu mẫu; BackEnd tiếp tục khóa và kiểm tra lại khi lưu.
                    const moiNhat = await docDuLieuDon('/' + thongTin.donHang.maDonHang, huy.signal);
                    const trangThaiCan = ({ 'xac-nhan': 'CHO_XAC_NHAN', 'tu-choi': 'CHO_XAC_NHAN', 'chuan-bi': 'DA_XAC_NHAN',
                        'ban-giao': 'DANG_LAM', 'giao-lai': 'GIAO_THAT_BAI', 'tra-banh': 'GIAO_THAT_BAI', 'huong-xu-ly': 'GIAO_THAT_BAI' })[loai];
                    if (moiNhat.donHang.trangThaiDon !== trangThaiCan) {
                        if (!conHieuLuc() || !khungThaoTac.isConnected) return;
                        closeModal();
                        await taiDanhSach();
                        if (conHieuLuc()) thongBao.textContent = 'Đơn đã thay đổi trạng thái. Đã tải lại danh sách, vui lòng mở lại đơn.';
                        return;
                    }
                    const nguoiGiao = ['ban-giao', 'giao-lai'].includes(loai) ? await docDuLieuDon('/nguoi-giao', huy.signal) : [];
                    if (!conHieuLuc() || !khungThaoTac.isConnected) return;
                    modal('Xử lý đơn hàng', hienThiBieuMauDon(loai, moiNhat, nguoiGiao));
                    ganLuuBieuMau(moiNhat);
                } catch (loi) {
                    if (conHieuLuc()) thongBao.textContent = loi.message;
                } finally {
                    if (nutThaoTac.isConnected) nutThaoTac.disabled = false;
                }
            }, { signal: huy.signal });
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message;
        } finally {
            dangMo = false;
            if (nut.isConnected) nut.disabled = false;
        }
    }, { signal: huy.signal });

    /** Thu thập dữ liệu theo phương án, giữ form khi lỗi nhập và chặn gửi lặp. */
    function ganLuuBieuMau(thongTin) {
        const form = document.querySelector('#xu-ly-don-13');
        let dangLuu = false;
        form.addEventListener('submit', async suKien => {
            suKien.preventDefault();
            if (dangLuu || !conHieuLuc()) return;
            const loai = form.dataset.loai;
            const duLieuForm = new FormData(form);
            const ghiChu = String(duLieuForm.get('ghiChu') || '').trim();
            const loiForm = form.querySelector('#loi-xu-ly-don-13');
            let thaoTac;
            let duLieu;
            if (['xac-nhan', 'tu-choi'].includes(loai)) {
                thaoTac = 'quyet-dinh';
                duLieu = { DongY: loai === 'xac-nhan', LyDo: ghiChu };
            } else if (loai === 'chuan-bi') {
                thaoTac = 'chuan-bi';
            } else if (loai === 'ban-giao') {
                thaoTac = 'ban-giao';
                duLieu = { MaNguoiGiaoHang: Number(duLieuForm.get('nguoiGiao')), DaBanGiaoThucTe: duLieuForm.has('daBanGiao') };
            } else {
                thaoTac = 'xu-ly-that-bai';
                duLieu = {
                    PhuongAn: ({ 'giao-lai': 'GIAO_LAI', 'tra-banh': 'TRA_BANH', 'huong-xu-ly': 'CHO_XU_LY' })[loai], GhiChu: ghiChu,
                    MaNguoiGiaoHang: duLieuForm.has('nguoiGiao') ? Number(duLieuForm.get('nguoiGiao')) : null,
                    DaBanGiaoThucTe: duLieuForm.has('daBanGiao'), DaNhanVaKiemTraBanh: duLieuForm.has('daNhanBanh'),
                    CacLoaiBanh: Array.from(form.querySelectorAll('[data-banh-hu]'), oNhap => ({ MaBanh: Number(oNhap.dataset.banhHu), SoLuongHu: Number(oNhap.value) }))
                };
            }

            dangLuu = true;
            const nutLuu = form.querySelector('[type="submit"]');
            nutLuu.disabled = true;
            loiForm.textContent = 'Đang lưu…';
            try {
                await guiXuLyDon(thongTin.donHang.maDonHang, thaoTac, duLieu, huy.signal);
                if (!conHieuLuc()) return;
                if (form.isConnected) closeModal();
                await taiDanhSach();
                if (conHieuLuc()) thongBao.textContent += ' · Đã lưu xử lý đơn.';
            } catch (loi) {
                if (!conHieuLuc() || !form.isConnected) return;
                loiForm.textContent = loi.message;
                if (loi.maHttp === 400) {
                    dangLuu = false;
                    nutLuu.disabled = false;
                } else {
                    // Có thể mất phản hồi sau commit; không tự gửi lại thao tác tồn/phân công.
                    loiForm.textContent += ' Đóng hộp thoại và Tra cứu lại trước khi tiếp tục.';
                    await taiDanhSach();
                }
            }
        }, { signal: huy.signal });
    }

    taiDanhSach();
}
