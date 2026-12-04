import { docDuLieuDon, guiXuLyDon } from '../../ApiClients/NhanVien/UC13_QuanLyDonHang/KhachQuanLyDon.js';
import { layPhienDangNhap } from '../../DungChung/UC01_DangNhap/PhienDangNhap.js';
import { modal, closeModal } from '../../DungChung/components.js';
import { cacTrangThaiDangXuLy, hienThiDanhSachDon, hienThiDongDon, hienThiChiTietDon, hienThiBieuMauDon } from './GiaoDienQuanLyDon.js';

let huyTrang;

/** Hủy phản hồi cũ khi đổi trang hoặc đăng xuất. */
export function huyXuLyQuanLyDon() {
    huyTrang?.abort();
    huyTrang = null;
}

/** Nối danh sách, thao tác nhanh và hộp chi tiết vào cùng các API UC-13 hiện có. */
export function taiTrangQuanLyDon() {
    huyXuLyQuanLyDon();
    const huy = new AbortController();
    huyTrang = huy;
    const phien = layPhienDangNhap();
    const trang = document.querySelector('#trang-quan-ly-don');
    const formLoc = trang.querySelector('#loc-don-13');
    const thongBao = trang.querySelector('#thong-bao-don-13');
    const danhSach = trang.querySelector('#danh-sach-don-13');
    let cacDonDaTai = [];
    let dangTai = false;
    let dangMo = false;
    let dangGhi = false;

    /** Chỉ cập nhật đúng trang và phiên đã phát sinh yêu cầu. */
    function conHieuLuc() {
        return !huy.signal.aborted && trang.isConnected && layPhienDangNhap()?.maTruyCap === phien?.maTruyCap;
    }

    /** Chặn gửi lặp hoặc đổi bộ lọc giữa lúc đọc/ghi để không cập nhật nhầm danh sách. */
    function khoaGiaoDien() {
        if (!conHieuLuc()) return;
        const dangCho = dangTai || dangMo || dangGhi;
        for (const o of formLoc.querySelectorAll('input,select,button')) o.disabled = dangCho;
        for (const nut of danhSach.querySelectorAll('button')) nut.disabled = dangCho;
    }

    /** Nhóm trạng thái chỉ phục vụ hiển thị; BackEnd vẫn kiểm tra quyền và từng thao tác. */
    function phuHopBoLoc(thongTin) {
        const boLoc = formLoc.elements.trangThai.value;
        const trangThai = thongTin.donHang.trangThaiDon;
        return boLoc === 'DANG_XU_LY' ? cacTrangThaiDangXuLy.includes(trangThai) : !boLoc || trangThai === boLoc;
    }

    /** Cập nhật số lượng theo đúng danh sách đang hiển thị. */
    function capNhatSoDon() {
        thongBao.textContent = cacDonDaTai.length ? `${cacDonDaTai.length} đơn phù hợp` : 'Không có đơn phù hợp.';
    }

    /** Đọc dữ liệu thật; từ khóa/bộ lọc được giữ lại khi tải lại sau lỗi hoặc xung đột. */
    async function taiDanhSach() {
        if (dangTai || !conHieuLuc()) return false;
        dangTai = true;
        khoaGiaoDien();
        cacDonDaTai = [];
        danhSach.innerHTML = '';
        thongBao.textContent = 'Đang tải đơn…';
        try {
            const boLoc = formLoc.elements.trangThai.value;
            const cacDon = await docDuLieuDon('?' + new URLSearchParams({
                trangThai: boLoc === 'DANG_XU_LY' ? '' : boLoc,
                tuKhoa: formLoc.elements.tuKhoa.value.trim()
            }), huy.signal);
            if (!conHieuLuc()) return false;
            cacDonDaTai = cacDon.filter(phuHopBoLoc);
            danhSach.innerHTML = hienThiDanhSachDon(cacDonDaTai);
            capNhatSoDon();
            return true;
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message + ' Bấm Tra cứu để thử lại.';
            return false;
        } finally {
            dangTai = false;
            khoaGiaoDien();
        }
    }

    /** Sau khi ghi, đọc lại trạng thái thật và chỉ thay dòng đó, giữ các đơn khác và bộ lọc. */
    async function capNhatDongDon(maDon) {
        const moiNhat = await docDuLieuDon('/' + maDon, huy.signal);
        if (!conHieuLuc()) return;
        const viTri = cacDonDaTai.findIndex(muc => muc.donHang.maDonHang === maDon);
        const dong = danhSach.querySelector(`[data-hang-don-13="${maDon}"]`);
        if (viTri < 0 || !dong) return;
        if (phuHopBoLoc(moiNhat)) {
            cacDonDaTai[viTri] = moiNhat;
            dong.outerHTML = hienThiDongDon(moiNhat);
        } else {
            cacDonDaTai.splice(viTri, 1);
            dong.remove();
            if (!cacDonDaTai.length) danhSach.innerHTML = hienThiDanhSachDon([]);
        }
        capNhatSoDon();
        thongBao.textContent += ' · Đã cập nhật trạng thái đơn.';
    }

    /** Kiểm tra lại trạng thái trước thao tác, không dùng trạng thái cũ trên nút làm kết quả nghiệp vụ. */
    async function docDonTruocThaoTac(maDon, loai) {
        const moiNhat = await docDuLieuDon('/' + maDon, huy.signal);
        if (!conHieuLuc()) return null;
        const trangThaiCan = ({ 'xac-nhan': 'CHO_XAC_NHAN', 'tu-choi': 'CHO_XAC_NHAN', 'chuan-bi': 'DA_XAC_NHAN',
            'ban-giao': 'DANG_LAM', 'giao-lai': 'GIAO_THAT_BAI', 'tra-banh': 'GIAO_THAT_BAI', 'huong-xu-ly': 'GIAO_THAT_BAI' })[loai];
        if (!trangThaiCan || moiNhat.donHang.trangThaiDon !== trangThaiCan) {
            await taiDanhSach();
            if (conHieuLuc()) {
                closeModal();
                thongBao.textContent = 'Đơn đã đổi trạng thái. Đã tải lại danh sách, vui lòng chọn thao tác hiện tại.';
            }
            return null;
        }
        return moiNhat;
    }

    /** Nút nhanh xác nhận/chuẩn bị gửi trực tiếp; bàn giao và các nhánh cần nhập giữ biểu mẫu cũ. */
    async function xuLyThaoTac(maDon, loai, thaoTacNhanh = false) {
        if (dangTai || dangMo || dangGhi || !conHieuLuc()) return;
        dangMo = true;
        khoaGiaoDien();
        let daGuiLenh = false;
        try {
            const moiNhat = await docDonTruocThaoTac(maDon, loai);
            if (!moiNhat || !conHieuLuc()) return;
            if (thaoTacNhanh && ['xac-nhan', 'chuan-bi'].includes(loai)) {
                daGuiLenh = true;
                await guiXuLyDon(maDon, loai === 'xac-nhan' ? 'quyet-dinh' : 'chuan-bi',
                    loai === 'xac-nhan' ? { DongY: true, LyDo: '' } : undefined, huy.signal);
                await capNhatDongDon(maDon);
            } else {
                const nguoiGiao = ['ban-giao', 'giao-lai'].includes(loai) ? await docDuLieuDon('/nguoi-giao', huy.signal) : [];
                if (!conHieuLuc()) return;
                modal('Xử lý đơn hàng', hienThiBieuMauDon(loai, moiNhat, nguoiGiao));
                ganLuuBieuMau(moiNhat);
            }
        } catch (loi) {
            if (!conHieuLuc()) return;
            // Không tự gửi lại POST khi mất phản hồi; chỉ đọc lại để xác định trạng thái thật.
            if (daGuiLenh && loi.maHttp !== 400) await taiDanhSach();
            if (conHieuLuc()) thongBao.textContent = loi.message + (daGuiLenh ? ' Kiểm tra trạng thái trước khi thao tác tiếp.' : '');
        } finally {
            dangMo = false;
            khoaGiaoDien();
        }
    }

    /** Giữ màn hình chi tiết để xem snapshot, từ chối đơn và xử lý các nhánh giao thất bại. */
    async function moChiTiet(maDon) {
        if (dangTai || dangMo || dangGhi || !conHieuLuc()) return;
        dangMo = true;
        khoaGiaoDien();
        try {
            const thongTin = await docDuLieuDon('/' + maDon, huy.signal);
            if (!conHieuLuc()) return;
            modal('Chi tiết đơn hàng', hienThiChiTietDon(thongTin));
            document.querySelector('#thao-tac-don-13').addEventListener('click', suKien => {
                const nut = suKien.target.closest('[data-thao-tac-don-13]');
                if (nut && !nut.disabled) xuLyThaoTac(maDon, nut.getAttribute('data-thao-tac-don-13'));
            }, { signal: huy.signal });
        } catch (loi) {
            if (conHieuLuc()) thongBao.textContent = loi.message;
        } finally {
            dangMo = false;
            khoaGiaoDien();
        }
    }

    formLoc.addEventListener('submit', suKien => {
        suKien.preventDefault();
        if (!dangMo && !dangGhi) taiDanhSach();
    }, { signal: huy.signal });
    danhSach.addEventListener('click', suKien => {
        const nhanh = suKien.target.closest('[data-xu-ly-nhanh-13]');
        if (nhanh && !nhanh.disabled) {
            xuLyThaoTac(Number(nhanh.getAttribute('data-ma-don-13')), nhanh.getAttribute('data-xu-ly-nhanh-13'), true);
            return;
        }
        const chiTiet = suKien.target.closest('[data-don-13]');
        if (chiTiet && !chiTiet.disabled) moChiTiet(Number(chiTiet.getAttribute('data-don-13')));
    }, { signal: huy.signal });

    /** Dùng lại biểu mẫu và payload UC-13 hiện có, vẫn xác nhận bàn giao/kiểm kê thực tế. */
    function ganLuuBieuMau(thongTin) {
        const form = document.querySelector('#xu-ly-don-13');
        let dangLuu = false;
        form.addEventListener('submit', async suKien => {
            suKien.preventDefault();
            if (dangLuu || dangGhi || !conHieuLuc() || !form.reportValidity()) return;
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
            dangGhi = true;
            khoaGiaoDien();
            const nutLuu = form.querySelector('[type="submit"]');
            nutLuu.disabled = true;
            loiForm.textContent = 'Đang lưu…';
            try {
                await guiXuLyDon(thongTin.donHang.maDonHang, thaoTac, duLieu, huy.signal);
                if (!conHieuLuc()) return;
                if (form.isConnected) closeModal();
                await capNhatDongDon(thongTin.donHang.maDonHang);
            } catch (loi) {
                if (!conHieuLuc()) return;
                if (form.isConnected) loiForm.textContent = loi.message;
                if (loi.maHttp === 400) {
                    dangLuu = false;
                    if (form.isConnected) nutLuu.disabled = false;
                } else {
                    if (form.isConnected) loiForm.textContent += ' Đóng hộp thoại và kiểm tra trạng thái trước khi tiếp tục.';
                    await taiDanhSach();
                }
            } finally {
                dangGhi = false;
                khoaGiaoDien();
            }
        }, { signal: huy.signal });
    }

    taiDanhSach();
}
