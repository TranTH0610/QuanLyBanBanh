import { hienThiKhungGiaoHang } from '../NguoiGiaoHang/UC09_KetQuaGiaoHang/GiaoDienKetQuaGiaoHang.js';
import { taiTrangGiaoHang, moThaoTacGiaoHang, luuKetQuaGiaoHang, huyXuLyGiaoHang } from '../NguoiGiaoHang/UC09_KetQuaGiaoHang/XuLyKetQuaGiaoHang.js';
import {
    layVaiTroCuaTrang, layTrangTheoVaiTro, layManHinhMacDinh,
    chuanHoaTrangTacNhan, ganTrangSauDangNhap
} from './UC01_DangNhap/TrangTheoTacNhan.js';
import { taiTrangTheoDoiDon, hoiHuyDon, xacNhanHuyDon, huyXuLyTheoDoiDon } from '../KhachHang/UC08_TheoDoiVaHuyDon/XuLyTheoDoiVaHuyDon.js';
import { taiTrangDatBanh, xacNhanDatBanh, huyXuLyDatBanh } from '../KhachHang/UC06_DatBanh/XuLyDatBanh.js';
import {
    taiGioHang, dongBoSoLuongGio, laySoLuongGio, xoaBoNhoGio, huyXuLyGioHang,
    themBanhThat, luuSoLuongGio, hoiXoaBanh, xacNhanXoaBanh
} from '../KhachHang/UC07_GioHang/XuLyGioHang.js';
import {state,save,reset,product,order,categories,audit,money,available,image,statuses} from './store.js';
import {icon,brand,desktopURL,esc,modal,closeModal,toast,field,formError,history} from './components.js';
import * as customerViews from '../KhachHang/views.js';
import { hienThiKhungTon } from '../NhanVien/UC15_QuanLyBanh/GiaoDienTraCuuTon.js';
import { taiTrangTon, huyTraCuuTon } from '../NhanVien/UC15_QuanLyBanh/XuLyTraCuuTon.js';
import { hienThiKhungKhachHang } from '../NhanVien/UC14_QuanLyKhachHang/GiaoDienTraCuuKhachHang.js';
import { taiTrangKhachHang, huyTraCuuKhachHang } from '../NhanVien/UC14_QuanLyKhachHang/XuLyTraCuuKhachHang.js';
import { hienThiKhungQuanLyDon } from '../NhanVien/UC13_QuanLyDonHang/GiaoDienQuanLyDon.js';
import { taiTrangQuanLyDon, huyXuLyQuanLyDon } from '../NhanVien/UC13_QuanLyDonHang/XuLyQuanLyDon.js';
import { hienThiKhungCOD } from '../NhanVien/UC10_DoiSoatCOD/GiaoDienDoiSoatCOD.js';
import { taiTrangCOD, huyXuLyCOD } from '../NhanVien/UC10_DoiSoatCOD/XuLyDoiSoatCOD.js';
import {layPhienDangNhap, layDuongDanSauDangNhap, xoaPhienDangNhap} from './UC01_DangNhap/PhienDangNhap.js';
import {xuLyDangNhap, huyDangNhapDangXuLy} from './UC01_DangNhap/XuLyDangNhap.js';
import {xuLyDangKy, huyDangKyDangXuLy} from '../KhachHang/UC02_DangKy/XuLyDangKy.js';
import {
    taiThongTinCaNhan, moBieuMauDiaChi, luuThongTinCaNhan, huyXuLyThongTinCaNhan
} from '../KhachHang/UC03_ThongTinCaNhan/XuLyThongTinCaNhan.js';
import {taiDuLieuXemBanh, huyTaiDuLieuXemBanh} from '../KhachHang/UC04_XemBanh/XuLyXemBanh.js';

const app=document.querySelector('#app');
let route='',params=new URLSearchParams(),returnRoute='orders';
function nav(hash){if(location.hash==='#'+hash)render();else location.hash=hash}
/** Đăng nhập dùng chung, chuyển đến đúng trang riêng mà không lưu phiên vào localStorage. */
function chuyenTrangSauDangNhap(manHinh) {
    ganTrangSauDangNhap(layPhienDangNhap().vaiTro, manHinh);
    xuLyDoiTrang();
}
/** Giữ nhãn dữ liệu mẫu và cung cấp thao tác kết thúc phiên cho mọi vai trò. */
function demoBar() {
    const phien = layPhienDangNhap();
    const vaiTroTrang = layVaiTroCuaTrang();
    const nhanThongTin = location.hash.startsWith('#staff/orders') ? 'LÒ VI SÓNG · XỬ LÝ ĐƠN HÀNG'
        : location.hash.startsWith('#staff/stock') ? 'LÒ VI SÓNG · TRA CỨU TỒN BÁNH'
        : location.hash.startsWith('#staff/customers') ? 'LÒ VI SÓNG · TRA CỨU KHÁCH HÀNG'
        : location.hash.startsWith('#staff/cod') ? 'LÒ VI SÓNG · BÀN GIAO COD'
        : vaiTroTrang === 'GIAO_HANG' ? 'LÒ VI SÓNG · KHÔNG GIAN GIAO HÀNG'
        : 'NGHIỆP VỤ DÙNG DỮ LIỆU MẪU · ĐĂNG NHẬP QUA API';
    const cacLienKet = [
        ['KHACH_HANG', 'Khách hàng', 'home'],
        ['NHAN_VIEN', 'Nhân viên', 'staff/orders'],
        ['GIAO_HANG', 'Giao hàng', 'driver']
    ].map(([vaiTro, nhan, manHinh]) => {
        const duongDan = vaiTro === vaiTroTrang ? '#' + manHinh : layTrangTheoVaiTro(vaiTro) + '#' + manHinh;
        return `<a href="${duongDan}" ${vaiTro === vaiTroTrang ? 'aria-current="page"' : ''}>${nhan}</a>`;
    }).join('');
    return `<div class="demo-bar">
        <span>${nhanThongTin}</span>
        <nav class="demo-links" aria-label="Chọn giao diện">
            ${cacLienKet}
            <a href="${desktopURL}">WinForms quản lý</a>
        </nav>
        ${phien
            ? `<button class="demo-reset nut-ket-thuc-phien" data-action="customer-logout">Đăng xuất</button>`
            : '<a class="demo-reset" href="#login">Đăng nhập</a>'}
    </div>`;
}
/** Hiển thị tên từ phiên API; không dùng tên khách mẫu làm danh tính đăng nhập. */
function header() {
    const phien = layPhienDangNhap();
    const duongDanTaiKhoan = phien ? layDuongDanSauDangNhap('profile') : 'login';

    return `<div class="announcement">Một chút ngọt ngào gửi đến tận nơi · Thanh toán tiền mặt khi nhận bánh</div>
        <header class="site-header"><div class="container main-nav">
            ${brand()}
            <nav class="nav-links" aria-label="Điều hướng chính">
                <a href="#home" class="${route === 'home' ? 'active' : ''}">Trang chủ</a>
                <a href="#menu" class="${['menu', 'product'].includes(route) ? 'active' : ''}">Menu bánh</a>
                <a href="#orders" class="${route === 'orders' ? 'active' : ''}">Đơn hàng của tôi</a>
            </nav>
            <div class="nav-actions">
                <a class="icon-btn" href="#menu?focus=search" aria-label="Tìm kiếm bánh">${icon('search')}</a>
                <a class="icon-btn" href="#cart" data-lien-ket-gio aria-label="Giỏ hàng, ${laySoLuongGio()} bánh">
                    ${icon('bag')}<span class="count" data-so-luong-gio aria-hidden="true" ${laySoLuongGio() ? '' : 'hidden'}>${laySoLuongGio()}</span>
                </a>
                <a class="account-link flex" href="#${duongDanTaiKhoan}">
                    ${icon('user')}<span>${esc(phien?.tenDangNhap || 'Đăng nhập')}</span>
                </a>
                <button class="icon-btn mobile-only" data-action="mobile-menu" aria-label="Mở menu điều hướng">
                    ${icon('menu')}
                </button>
            </div>
        </div></header>`;
}
function footer(){return `<footer class="site-footer"><div class="container"><div class="footer-grid"><div>${brand()}<p>Một chút ngọt ngào, một ngày thật xinh.</p><p>Bánh thành phẩm · Giao tận nơi · Thanh toán COD</p></div><div><h3>Ghé Lò Vi Sóng</h3><a href="#menu">Menu bánh</a><a href="#orders">Theo dõi đơn hàng</a><a href="#profile">Thông tin cá nhân</a></div><div><h3>Lò luôn sẵn lòng</h3><p>Đơn hàng được nhân viên xác nhận<br>trước khi chuẩn bị và bàn giao.</p><a href="#cart">Giỏ bánh của bạn ${icon('arrow')}</a></div></div><div class="footer-bottom"><span>© 2026 LÒ VI SÓNG</span><span>Bản thiết kế tương tác · Dữ liệu lưu trên trình duyệt</span></div></div></footer>`}
function render(){
 const raw=(location.hash.slice(1)||layManHinhMacDinh()).split('?');const [base,id]=raw[0].split('/');route=base;params=new URLSearchParams(raw[1]||'');
 const phien = layPhienDangNhap();
 if (chuanHoaTrangTacNhan(route, params, phien)) {
     return;
 }
 // Cờ này chỉ giúp các màn hình mẫu tương thích; router luôn đọc phiên API trong bộ nhớ.
 state.customerSession = phien?.vaiTro === 'KHACH_HANG';
 const vaiTroCan = route === 'staff' ? 'NHAN_VIEN'
     : route === 'driver' ? 'GIAO_HANG'
     : ['orders', 'profile', 'checkout', 'cart'].includes(route) ? 'KHACH_HANG' : null;
 if (vaiTroCan && phien && phien.vaiTro !== vaiTroCan) {
     nav(layDuongDanSauDangNhap());
     return;
 }
 if (['staff', 'driver'].includes(route) && !phien) {
     nav('login?role=' + route);
     return;
 }
 let content;
 if (route === 'login' && layVaiTroCuaTrang() !== 'KHACH_HANG') {
     const vaiTro = layVaiTroCuaTrang() === 'NHAN_VIEN' ? 'staff' : 'driver';
     returnRoute = layManHinhMacDinh();
     app.innerHTML = demoBar() + `<main id="main" tabindex="-1">${customerViews.auth(false, vaiTro)}</main>`;
     document.title = 'LÒ VI SÓNG — Đăng nhập ' + (vaiTro === 'staff' ? 'nhân viên' : 'giao hàng');
     return;
 }
 if (route === 'staff') {
     const section = id || 'orders';
     content = section === 'stock' ? hienThiKhungTon() : section === 'customers' ? hienThiKhungKhachHang()
         : section === 'cod' ? hienThiKhungCOD() : hienThiKhungQuanLyDon();
     app.innerHTML = demoBar() + content;
     document.title = 'LÒ VI SÓNG — Nhân viên cửa hàng';
     if (section === 'cod') taiTrangCOD();
     if (section === 'customers') taiTrangKhachHang();
     if (section === 'stock') taiTrangTon();
     if (!['stock', 'customers', 'cod'].includes(section)) taiTrangQuanLyDon();
     return;
 }
 if (route === 'driver') {
     app.innerHTML = demoBar() + hienThiKhungGiaoHang(phien.tenDangNhap);
     document.title = 'LÒ VI SÓNG — Giao hàng';
     void taiTrangGiaoHang();
     return;
 }
 if (['orders', 'profile', 'checkout'].includes(route) && !state.customerSession) {
     returnRoute = ['checkout', 'orders'].includes(route) && params.get('maDon')
         ? route + '?maDon=' + encodeURIComponent(params.get('maDon')) : route;
     content = customerViews.auth(false);
 }
 else if(route==='menu')content=customerViews.menu(params);
 else if(route==='product')content=customerViews.detail(id);
 else if(route==='cart')content=customerViews.cart();
 else if(route==='checkout')content=customerViews.checkout();
 else if(route==='orders')content=customerViews.orders(params);
 else if(route==='profile')content=customerViews.profile();
 else if(route==='login'||route==='register'){returnRoute=params.get('next')||returnRoute;content=customerViews.auth(route==='register',['staff','driver'].includes(params.get('role'))?params.get('role'):'customer')}
 else{route='home';content=customerViews.home()}
 app.innerHTML=demoBar()+header()+`<main id="main" tabindex="-1">${content}</main>`+footer();
 document.title='LÒ VI SÓNG — '+({home:'Một chút ngọt ngào',menu:'Menu bánh',cart:'Giỏ bánh',checkout:'Đặt bánh',orders:'Đơn hàng của tôi',profile:'Thông tin cá nhân',login:'Đăng nhập',register:'Đăng ký',product:'Chi tiết bánh'}[route]||'Bánh Lò Vi Sóng');
 if(params.get('focus')==='search')queueMicrotask(()=>document.querySelector('#search')?.focus());
 if (route === 'orders' && state.customerSession) {
     void taiTrangTheoDoiDon(params);
 }
 if (route === 'checkout' && state.customerSession) {
     void taiTrangDatBanh(params.get('maDon') || '');
 }
 if (route === 'profile' && state.customerSession) {
     void taiThongTinCaNhan();
 }
 if (route === 'cart') {
     void taiGioHang();
 } else {
     void dongBoSoLuongGio();
 }
 if (['home', 'menu', 'product'].includes(route)) {
     void taiDuLieuXemBanh(route, id, params);
 }
}
function confirmBox(title,body,action,id,label='Xác nhận'){modal(title,`<p>${body}</p><div class="modal-actions"><button class="btn secondary" data-action="close-modal">Quay lại</button><button class="btn" data-action="${action}" data-id="${id||''}">${label}</button></div>`)}
function reasonForm(title,handler,id,label='Xác nhận',extra=''){modal(title,`<form data-form="${handler}" data-id="${id}">${extra}${field('Lý do','reason','',{textarea:true,full:true})}<p class="screen-note">Cần nhập lý do để lưu lại lịch sử xử lý.</p><div class="modal-actions"><button type="button" class="btn secondary" data-action="close-modal">Quay lại</button><button class="btn">${label}</button></div></form>`)}
function editCake(id){const p=product(id);modal(p?'Cập nhật thông tin bánh':'Thêm một chiếc bánh mới',`<form data-form="cake" data-id="${p?.id||''}"><div class="form-grid">${field('Tên bánh','name',p?.name||'',{required:true,max:150,full:true})}<div class="form-field"><label for="category">Danh mục</label><select id="category" name="category">${categories.slice(1).map(c=>`<option ${c===p?.category?'selected':''}>${c}</option>`).join('')}</select></div>${field('Đơn giá (₫)','price',p?.price||45000,{required:true,type:'number',min:1,step:'0.01'})}${!p?field('Tồn bánh ban đầu','stock',0,{required:true,type:'number',min:0,step:1}):''}<div class="form-field ${p?'full':''}"><label for="image">Ảnh minh họa từ thư viện</label><select id="image" name="image">${[['strawberry','Bánh dâu'],['berry','Bánh trái mọng'],['celebration','Bánh kem trắng'],['cupcake','Cupcake'],['chocolate','Chocolate'],['croissant','Croissant'],['dessert','Tráng miệng'],['bakery','Bánh nướng']].map(([v,l])=>`<option value="${v}" ${v===p?.image?'selected':''}>${l}</option>`).join('')}</select></div>${field('Mô tả bánh','description',p?.description||'',{textarea:true,full:true,max:500})}</div><label style="margin-top:18px"><input type="checkbox" name="active" ${p?.active!==false?'checked':''}> Đang kinh doanh</label><div class="modal-actions"><button class="btn secondary" type="button" data-action="close-modal">Hủy</button><button class="btn">${p?'Lưu thay đổi':'Thêm bánh'}</button></div></form>`)}
function editStaff(id){const s=state.staff.find(s=>s.id===Number(id));modal(s?'Cập nhật nhân viên':'Tạo tài khoản nhân viên',`<form data-form="employee" data-id="${s?.id||''}"><div class="form-grid">${field('Họ và tên','name',s?.name||'',{required:true,max:100,full:true})}${field('Số điện thoại','phone',s?.phone||'',{required:true,type:'tel',max:15,pattern:'[0-9+ ]{9,15}'})}${field('Tên đăng nhập','username',s?.username||'',{required:true,max:50})}<div class="form-field full"><label for="staff-role">Vai trò</label><select id="staff-role" name="role"><option value="NHAN_VIEN" ${s?.role==='NHAN_VIEN'?'selected':''}>Nhân viên cửa hàng</option><option value="GIAO_HANG" ${s?.role==='GIAO_HANG'?'selected':''}>Người giao hàng</option></select></div></div><p class="notice">Mẫu giao diện tạo hồ sơ và phân vai. Cấp mật khẩu sẽ thực hiện qua BackEnd khi triển khai xác thực.</p><div class="modal-actions"><button class="btn secondary" type="button" data-action="close-modal">Hủy</button><button class="btn">Lưu hồ sơ mẫu</button></div></form>`)}

document.addEventListener('click',event=>{
 const target=event.target.closest('[data-action]');if(!target||target.disabled)return;
 const action=target.dataset.action,id=target.dataset.id;
 try{
  if(action==='close-modal'){closeModal();return}
  if (action === 'tai-lai-giao-hang') {
      void taiTrangGiaoHang();
      return;
  }
  if (['xem-lan-giao', 'bao-giao-thanh-cong', 'bao-giao-that-bai'].includes(action)) {
      void moThaoTacGiaoHang(id, action);
      return;
  }
  if (action === 'tai-lai-don') {
      void taiTrangTheoDoiDon(params);
      return;
  }
  if (action === 'hoi-huy-don') {
      hoiHuyDon();
      return;
  }
  if (action === 'tai-lai-dat-banh') {
      void taiTrangDatBanh(params.get('maDon') || '');
      return;
  }
  if (action === 'tai-lai-banh') {
      render();
      return;
  }
  if (action === 'them-dia-chi' || action === 'sua-dia-chi') {
      moBieuMauDiaChi(action === 'sua-dia-chi' ? id : null);
      return;
  }
  if (action === 'tai-lai-ho-so') {
      void taiThongTinCaNhan();
      return;
  }
  if(action==='desktop-help'){modal('Quản lý bằng Windows Forms',`<p>Quản lý sử dụng ứng dụng C# Windows Forms trên Windows, không dùng giao diện Web.</p><p class="notice" style="margin-top:16px">Mở <b>QuanLyBanBanh.sln</b> bằng Visual Studio và chạy project <b>LoViSong.Desktop</b>.</p><p class="screen-note">Hoặc chạy FrontEnd/Desktop/StartDesktop.ps1 trên máy.</p>`);return}
  if (action === 'them-banh-that') {
      void themBanhThat(target);
      return;
  }
  if (action === 'tai-lai-gio') {
      void taiGioHang();
      return;
  }
  if (action === 'xoa-banh-that') {
      hoiXoaBanh(id);
      return;
  }
  if (action === 'xac-nhan-xoa-banh-that') {
      void xacNhanXoaBanh(target);
      return;
  }
  if(action==='mobile-menu'){modal('Ghé Lò Vi Sóng',`<nav class="stack"><a class="btn secondary full" data-action="mobile-nav" href="#home">Trang chủ</a><a class="btn secondary full" data-action="mobile-nav" href="#menu">Menu bánh</a><a class="btn secondary full" data-action="mobile-nav" href="#orders">Đơn hàng của tôi</a><a class="btn secondary full" data-action="mobile-nav" href="#${state.customerSession?'profile':'login'}">${state.customerSession?'Thông tin cá nhân':'Đăng nhập'}</a></nav>`);return}
  if(action==='mobile-nav'){closeModal();return}
  if (action === 'customer-logout') {
      xoaBoNhoGio();
      xoaPhienDangNhap();
      state.customerSession = false;
      nav('home');
      toast('Đã đăng xuất.');
      return;
  }
  if(action==='edit-cake'){editCake(id);return}
  if(action==='toggle-cake'){const p=product(id);confirmBox(p.active?'Tạm ngừng bán bánh?':'Mở bán bánh?',`${esc(p.name)}. Các đơn đã đặt giữ nguyên tên và đơn giá.`,'confirm-toggle-cake',id);return}
  if(action==='confirm-toggle-cake'){const p=product(id);p.active=!p.active;audit((p.active?'Mở bán ':'Ngừng bán ')+p.name);save();closeModal();render();toast('Đã cập nhật trạng thái kinh doanh.');return}
  if(action==='edit-staff'){editStaff(id);return}
  if(action==='toggle-staff'){const s=state.staff.find(s=>s.id===Number(id));confirmBox(s.active?'Khóa tài khoản nhân viên?':'Mở tài khoản nhân viên?',`${esc(s.name)}. Lịch sử đơn và COD vẫn được giữ nguyên.`,'confirm-toggle-staff',id);return}
  if(action==='confirm-toggle-staff'){const s=state.staff.find(s=>s.id===Number(id));s.active=!s.active;audit((s.active?'Mở ':'Khóa ')+'tài khoản '+s.name);save();closeModal();render();toast('Đã cập nhật trạng thái tài khoản.');return}
  if(action==='reset'){confirmBox('Đặt lại dữ liệu bản thiết kế?','Giỏ hàng, đơn và các thay đổi minh họa trên trình duyệt này sẽ trở về dữ liệu mẫu ban đầu. Database thật không bị tác động.','confirm-reset',null,'Đặt lại');return}
  if(action==='confirm-reset'){reset();closeModal();render();toast('Đã đặt lại dữ liệu mẫu.');return}
 }catch(error){toast(error.message)}
});

document.addEventListener('submit',event=>{
 const form=event.target.closest('form[data-form]');if(!form)return;event.preventDefault();
 if (['giao-thanh-cong-that', 'giao-that-bai-that'].includes(form.dataset.form)) {
     void luuKetQuaGiaoHang(form);
     return;
 }
 if (form.dataset.form === 'huy-don-that') {
     void xacNhanHuyDon(form);
     return;
 }
 if (form.dataset.form === 'dat-banh') {
     void xacNhanDatBanh(form);
     return;
 }
 if (form.dataset.form === 'login') {
     void xuLyDangNhap(form, returnRoute, chuyenTrangSauDangNhap);
     return;
 }
 if (form.dataset.form === 'register') {
     void xuLyDangKy(form, nav);
     return;
 }
 if (form.dataset.form === 'profile' || form.dataset.form === 'dia-chi-ca-nhan') {
     void luuThongTinCaNhan(form);
     return;
 }
 if (form.dataset.form === 'them-banh-that') {
     void themBanhThat(form, Number(new FormData(form).get('soLuong')));
     return;
 }
 if (form.dataset.form === 'doi-so-luong-that') {
     void luuSoLuongGio(form);
     return;
 }
 const name=form.dataset.form,id=form.dataset.id,data=Object.fromEntries(new FormData(form));
 try{
  if(name==='filter'){nav('menu?'+new URLSearchParams(data));return}
  if(name==='cake-filter'){nav('admin/cakes?'+new URLSearchParams(data));return}
  if(name==='employee-filter'){nav('admin/staff?'+new URLSearchParams(data));return}
  if(name==='report-filter'){if(data.from>data.to)throw Error('Ngày bắt đầu không được sau ngày kết thúc.');nav('admin/reports?'+new URLSearchParams(data));return}
  if(name==='stock'){
   const p=product(id),change=Number(data.change);if(!Number.isInteger(change)||change===0)throw Error('Số lượng thay đổi phải là số nguyên khác 0.');if(!data.reason.trim())throw Error('Hãy nhập lý do điều chỉnh.');if(p.stock+change<p.reserved||p.stock+change>2147483647)throw Error('Lượng tồn mới phải đủ cho số đang giữ và không vượt giới hạn INT.');p.stock+=change;audit('Điều chỉnh tồn '+p.name+': '+(change>0?'+':'')+change+' · '+data.reason.trim());save()
  }
  else if(name==='cake'){
   const p=product(id),price=Number(data.price),stock=Number(data.stock||0);if(!data.name.trim())throw Error('Tên bánh không được trống.');if(!Number.isFinite(price)||price<=0||price>999999999999.99)throw Error('Giá bánh phải lớn hơn 0 và trong giới hạn dữ liệu.');if(state.products.some(x=>x.id!==p?.id&&x.name.toLowerCase()===data.name.trim().toLowerCase()))throw Error('Tên bánh đã tồn tại.');if(!p&&(!Number.isInteger(stock)||stock<0||stock>2147483647))throw Error('Tồn ban đầu phải là số nguyên không âm.');const values={name:data.name.trim(),category:data.category,price:Math.round(price*100)/100,image:data.image,description:data.description.trim(),active:data.active==='on'};if(p)Object.assign(p,values);else state.products.push({id:Math.max(...state.products.map(x=>x.id))+1,stock,reserved:0,badge:'Bánh mới',...values});audit((p?'Cập nhật bánh ':'Thêm bánh ')+values.name);save()
  }
  else if(name==='employee'){
   const s=state.staff.find(s=>s.id===Number(id));if(!data.name.trim()||!data.username.trim())throw Error('Hãy nhập đủ họ tên và tên đăng nhập.');if(state.staff.some(x=>x.id!==s?.id&&(x.phone===data.phone.trim()||x.username.toLowerCase()===data.username.trim().toLowerCase())))throw Error('Số điện thoại hoặc tên đăng nhập đã có.');if(s&&s.role!==data.role&&state.orders.some(o=>o.driverId===s.id&&o.status==='DANG_GIAO'))throw Error('Nhân viên còn đơn đang giao; hãy xử lý phân công trước khi đổi vai trò.');const values={name:data.name.trim(),phone:data.phone.trim(),username:data.username.trim(),role:data.role};if(s)Object.assign(s,values);else state.staff.push({id:Math.max(...state.staff.map(x=>x.id))+1,active:true,...values});audit((s?'Cập nhật ':'Tạo hồ sơ ')+values.name);save()
  }
  else return;
  closeModal();render();toast('Đã lưu thay đổi trong bản thiết kế.');
 }catch(error){formError(form,error)}
});

document.querySelector('#modal').addEventListener('click',e=>{if(e.target===e.currentTarget){const r=e.currentTarget.getBoundingClientRect();if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)closeModal()}});
/** Hủy đăng nhập chờ trước khi dựng trang mới, tránh phản hồi cũ tự chuyển trang. */
function xuLyDoiTrang() {
    huyDangNhapDangXuLy();
    huyDangKyDangXuLy();
    huyXuLyThongTinCaNhan();
    huyTaiDuLieuXemBanh();
    huyXuLyGioHang();
    huyXuLyDatBanh();
    huyXuLyTheoDoiDon();
    huyXuLyGiaoHang();
    huyXuLyCOD();
    huyXuLyQuanLyDon();
    huyTraCuuKhachHang();
    huyTraCuuTon();
    document.querySelector('#modal').close();
    render();
    window.scrollTo(0, 0);
    document.querySelector('#main')?.focus({ preventScroll: true });
}
window.addEventListener('hashchange', xuLyDoiTrang);
window.addEventListener('lvs:het-phien', () => {
    xoaBoNhoGio();
    nav('login');
    toast('Phiên đã hết hạn. Vui lòng đăng nhập lại.');
});
/** Cập nhật bộ đếm mà không dựng lại trang hoặc làm mất form đang nhập. */
window.addEventListener('lvs:gio-hang-cap-nhat', () => {
    const soLuong = laySoLuongGio();
    const nhan = document.querySelector('[data-so-luong-gio]');
    if (nhan) {
        nhan.textContent = soLuong;
        nhan.hidden = soLuong === 0;
    }
    document.querySelector('[data-lien-ket-gio]')?.setAttribute('aria-label', 'Giỏ hàng, ' + soLuong + ' bánh');
});
window.addEventListener('storage',e=>{if(e.key==='lo-vi-song-design-v1')location.reload()});
render();
