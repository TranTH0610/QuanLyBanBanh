const KEY='lo-vi-song-design-v1';
export const categories=['Tất cả bánh','Bánh kem','Bánh mousse','Cupcake','Bánh chocolate','Bánh nướng'];
export const statuses={CHO_XAC_NHAN:['Chờ xác nhận','amber'],DA_XAC_NHAN:['Đã xác nhận','blue'],DANG_LAM:['Đang chuẩn bị','blue'],DANG_GIAO:['Đang giao','blue'],GIAO_THAT_BAI:['Giao thất bại','red'],HOAN_THANH:['Hoàn thành','green'],DA_HUY:['Đã hủy','gray'],TU_CHOI:['Đã từ chối','red']};
export const money=n=>new Intl.NumberFormat('vi-VN',{style:'currency',currency:'VND',maximumFractionDigits:0}).format(n);
export const image=name=>new URL('../Assets/images/'+name+'.jpg',import.meta.url).href;
export const date=value=>new Intl.DateTimeFormat('vi-VN',{day:'2-digit',month:'2-digit',year:'numeric'}).format(new Date(value));
export const shortTime=value=>new Intl.DateTimeFormat('vi-VN',{hour:'2-digit',minute:'2-digit',day:'2-digit',month:'2-digit'}).format(new Date(value));
const now=()=>new Date().toISOString();
function seed(){
 const products=[
 {id:1,name:'Strawberry Cloud',category:'Bánh kem',price:285000,stock:18,reserved:0,image:'strawberry',badge:'Được yêu thích',active:true,description:'Lớp kem mềm nhẹ, cốt bánh bông lan và dâu tây tươi. Một chút chua thanh cân bằng vị ngọt dịu, dành cho những cuộc hẹn thật xinh.'},
 {id:2,name:'Berry Garden Tart',category:'Bánh nướng',price:325000,stock:12,reserved:0,image:'berry',badge:'Mới ra lò',active:true,description:'Vỏ bánh nướng thơm giòn ôm trọn phần nhân trái mọng chua ngọt. Được chuẩn bị sẵn và đóng hộp cẩn thận trước khi giao.'},
 {id:3,name:'Chocolate Celebration',category:'Bánh chocolate',price:395000,stock:9,reserved:0,image:'celebration',badge:'Cho ngày đặc biệt',active:true,description:'Cốt chocolate đậm đà kết hợp lớp kem cacao mềm mượt. Chiếc bánh ngọt ngào để cùng nhau lưu lại những khoảnh khắc đáng nhớ.'},
 {id:4,name:'Little Cloud Cupcake',category:'Cupcake',price:45000,stock:30,reserved:0,image:'cupcake',badge:'Nhỏ xinh',active:true,description:'Một phần cupcake nhỏ xinh với lớp kem mềm. Vừa đủ ngọt cho giờ nghỉ, một món quà nhỏ hay một buổi chiều chậm rãi.'},
 {id:5,name:'Chocolate Daydream',category:'Bánh chocolate',price:315000,stock:14,reserved:0,image:'chocolate',badge:'Đậm vị cacao',active:true,description:'Chocolate đậm đà cùng cốt bánh mềm ẩm. Một lựa chọn dễ thương dành cho những ai luôn để dành chỗ cho món tráng miệng.'},
 {id:6,name:'Butter Croissant',category:'Bánh nướng',price:39000,stock:24,reserved:0,image:'croissant',badge:'Thơm bơ',active:true,description:'Các lớp bánh mỏng nhẹ, bên ngoài giòn và thơm hương bơ. Bánh thành phẩm sẵn sàng cho một bữa sáng thong thả.'},
 {id:7,name:'Sweet Berry Cup',category:'Bánh mousse',price:65000,stock:16,reserved:0,image:'dessert',badge:'Ngọt ngào vừa đủ',active:true,description:'Kem mềm và trái mọng trong một phần tráng miệng nhỏ. Được đóng gói riêng, phù hợp để thưởng thức hoặc gửi tặng.'},
 {id:8,name:'Little Butter Bun',category:'Bánh nướng',price:35000,stock:0,reserved:0,image:'bakery',badge:'Hẹn bạn mẻ sau',active:true,description:'Bánh bơ mềm thơm, một món bánh quen thuộc cho cả nhà. Hiện đã hết số lượng khả dụng, bạn có thể quay lại sau.'}
 ];
 const customers=[{id:1,name:'Nguyễn An Nhiên',phone:'0901234567',email:'annhien@example.test',address:'24 Nguyễn Thị Minh Khai, Phường Sài Gòn, TP. HCM',active:true},{id:2,name:'Trần Minh Anh',phone:'0902345678',email:null,address:'16 Võ Văn Tần, Phường Xuân Hòa, TP. HCM',active:true}];
 const staff=[{id:1,name:'Lê Gia Huy',phone:'0903456789',username:'giaohang01',role:'GIAO_HANG',active:true},{id:2,name:'Phạm Thu Hà',phone:'0904567890',username:'nhanvien01',role:'NHAN_VIEN',active:true}];
 const create=(id,customerId,status,productId,qty,days,driverId=null)=>{
  const p=products.find(x=>x.id===productId),c=customers.find(x=>x.id===customerId),created=new Date(Date.now()-days*86400000).toISOString();
  return {id,code:'LVS'+id,customerId,status,recipient:c.name,phone:c.phone,address:c.address,note:'',fee:25000,total:p.price*qty+25000,created,items:[{productId:p.id,name:p.name,price:p.price,qty,image:p.image}],driverId,attempt:driverId?1:0,history:[{status:'CHO_XAC_NHAN',at:created,note:'Đã nhận yêu cầu đặt bánh.'},{status,at:created,note:'Dữ liệu minh họa cho bản thiết kế.'}],receipt:status==='HOAN_THANH'?{amount:p.price*qty+25000,at:created,handed:null,reconciliation:null,note:''}:null};
 };
 const orders=[create(1024,1,'CHO_XAC_NHAN',1,1,0),create(1025,2,'CHO_XAC_NHAN',4,4,0),create(1026,2,'DA_XAC_NHAN',3,1,0),create(1027,1,'DANG_LAM',2,1,0),create(1028,1,'DANG_GIAO',5,1,0,1),create(1029,2,'GIAO_THAT_BAI',7,2,0,1),create(1030,1,'HOAN_THANH',1,1,1,1),create(1031,2,'HOAN_THANH',3,1,2,1)];
 for(const o of orders.filter(o=>!['HOAN_THANH','DA_HUY','TU_CHOI'].includes(o.status)))for(const i of o.items)products.find(p=>p.id===i.productId).reserved+=i.qty;
 return {products,customers,staff,orders,cart:[],customerSession:false,audit:[],nextId:1032};
}
function read(){try{const s=JSON.parse(localStorage.getItem(KEY));if(s?.products&&s?.orders&&s?.customers&&s?.staff&&Array.isArray(s.cart))return s}catch{}return seed()}
export let state=read();
export const available=p=>p.stock-p.reserved;
export const product=id=>state.products.find(p=>p.id===Number(id));
export const order=id=>state.orders.find(o=>o.id===Number(id));
export const customer=id=>state.customers.find(c=>c.id===Number(id));
export const cartCount=()=>state.cart.reduce((sum,i)=>sum+i.qty,0);
export const cartTotal=()=>state.cart.reduce((sum,i)=>sum+product(i.productId).price*i.qty,0);
/** Lưu dữ liệu minh họa; không lưu phiên xác thực vào localStorage. */
export function save() {
    try {
        const duLieuMau = { ...state, customerSession: false };
        localStorage.setItem(KEY, JSON.stringify(duLieuMau));
    } catch {
        // Trình duyệt có thể chặn lưu trữ; dữ liệu mẫu vẫn dùng được trong bộ nhớ.
    }

    window.dispatchEvent(new CustomEvent('lvs:updated'));
}
export function audit(text){state.audit.unshift({text,at:now()});state.audit=state.audit.slice(0,50)}
export function reset(){state=seed();save()}
export function cartAdd(id,qty=1){const p=product(id);if(!p?.active)throw Error('Bánh hiện không được kinh doanh.');const i=state.cart.find(i=>i.productId===p.id);if(qty<1||(i?.qty||0)+qty>available(p))throw Error('Số lượng bánh khả dụng không đủ.');if(i)i.qty+=qty;else state.cart.push({productId:p.id,qty});save()}
export function cartChange(id,delta){const i=state.cart.find(i=>i.productId===Number(id));if(!i)return;const q=i.qty+delta;if(q<1)return;if(q>available(product(id)))throw Error('Số lượng đã vượt lượng bánh khả dụng.');i.qty=q;save()}
export function cartRemove(id){state.cart=state.cart.filter(i=>i.productId!==Number(id));save()}
export function placeOrder(data){
 if(!state.customerSession)throw Error('Hãy đăng nhập tài khoản mẫu trước khi đặt bánh.');
 if(!customer(1).active)throw Error('Tài khoản đang bị khóa. Vui lòng liên hệ cửa hàng.');
 if(!state.cart.length)throw Error('Giỏ hàng đang trống.');
 for(const i of state.cart){const p=product(i.productId);if(!p?.active||i.qty>available(p))throw Error(p.name+' không còn đủ số lượng. Vui lòng kiểm tra giỏ hàng.');}
 const items=state.cart.map(i=>{const p=product(i.productId);return {productId:p.id,name:p.name,price:p.price,qty:i.qty,image:p.image}});
 const id=state.nextId++,created=now();const o={id,code:'LVS'+id,customerId:1,status:'CHO_XAC_NHAN',recipient:data.recipient,phone:data.phone,address:data.address,note:data.note,fee:25000,total:cartTotal()+25000,created,items,driverId:null,attempt:0,receipt:null,history:[{status:'CHO_XAC_NHAN',at:created,note:'Đơn được tạo; số lượng bánh đã được giữ.'}]};
 for(const i of items)product(i.productId).reserved+=i.qty;
 state.orders.unshift(o);state.cart=[];save();return o;
}
export function transition(id,next,note='',driverId=null,amount=null){
 const o=order(id);if(!o)throw Error('Không tìm thấy đơn hàng.');
 const allowed={CHO_XAC_NHAN:['DA_XAC_NHAN','DA_HUY','TU_CHOI'],DA_XAC_NHAN:['DANG_LAM'],DANG_LAM:['DANG_GIAO'],DANG_GIAO:['HOAN_THANH','GIAO_THAT_BAI'],GIAO_THAT_BAI:['DANG_GIAO','DA_HUY']};
 if(!allowed[o.status]?.includes(next))throw Error('Trạng thái đơn đã thay đổi. Vui lòng kiểm tra lại.');
 if(['TU_CHOI','GIAO_THAT_BAI'].includes(next)&&!note.trim())throw Error('Vui lòng nhập lý do.');
 if(next==='DANG_GIAO'){const s=state.staff.find(s=>s.id===Number(driverId)&&s.active&&s.role==='GIAO_HANG');if(!s)throw Error('Hãy chọn người giao hàng đang hoạt động.');o.driverId=s.id;o.attempt+=1;}
 if(next==='HOAN_THANH'){
  if(o.receipt)throw Error('Đơn đã có phiếu thu.');
  if(Number(amount)!==o.total)throw Error('Phải thu đủ '+money(o.total)+' mới có thể hoàn thành.');
  for(const i of o.items){const p=product(i.productId);if(p.reserved<i.qty||p.stock<i.qty)throw Error('Số lượng tồn không hợp lệ.');}
  for(const i of o.items){const p=product(i.productId);p.stock-=i.qty;p.reserved-=i.qty;}
  o.receipt={amount:o.total,at:now(),handed:null,reconciliation:null,note:''};
 }
 if(['DA_HUY','TU_CHOI'].includes(next))for(const i of o.items)product(i.productId).reserved-=i.qty;
 o.status=next;o.history.push({status:next,at:now(),note});audit(o.code+': '+statuses[next][0]);save();
}
export function handover(id,amount){const o=order(id);if(!o?.receipt||o.status!=='HOAN_THANH')throw Error('Đơn chưa có phiếu thu COD hợp lệ.');if(o.receipt.handed!==null)throw Error('Khoản tiền đã được ghi nhận bàn giao.');if(!Number.isFinite(amount)||amount<0)throw Error('Số tiền không được âm.');o.receipt.handed=amount;o.receipt.reconciliation=amount===o.receipt.amount?'DU_TIEN':amount<o.receipt.amount?'THIEU_TIEN':'THUA_TIEN';audit('Nhận bàn giao COD '+o.code);save()}
