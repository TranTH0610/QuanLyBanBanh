import {image,money,available,statuses,shortTime} from './store.js';
export const esc=value=>String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const paths={
 bag:'<path d="M5 7h14l1 14H4L5 7Z"/><path d="M8 8V6a4 4 0 0 1 8 0v2"/>',
 search:'<circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/>',
 user:'<circle cx="12" cy="8" r="4"/><path d="M4 21v-2a8 8 0 0 1 16 0v2"/>',
 arrow:'<path d="M4 12h15m-6-6 6 6-6 6"/>',chevron:'<path d="m9 5 7 7-7 7"/>',
 plus:'<path d="M12 5v14M5 12h14"/>',minus:'<path d="M5 12h14"/>',close:'<path d="m6 6 12 12M6 18 18 6"/>',
 heart:'<path d="M20.8 4.6a5.5 5.5 0 0 0-7.8 0L12 5.7l-1.1-1.1a5.5 5.5 0 0 0-7.8 7.8L12 21l8.8-8.6a5.5 5.5 0 0 0 0-7.8Z"/>',
 truck:'<path d="M1 5h13v12H1zM14 9h4l4 4v4h-8"/><circle cx="5" cy="18" r="2"/><circle cx="18" cy="18" r="2"/>',
 box:'<path d="m12 2 9 5v10l-9 5-9-5V7l9-5Zm0 10v10M3 7l9 5 9-5M7.5 4.5l9 5v4"/>',
 check:'<path d="m5 12 4 4L19 6"/>',clock:'<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
 pin:'<path d="M20 10c0 6-8 12-8 12S4 16 4 10a8 8 0 1 1 16 0Z"/><circle cx="12" cy="10" r="2.5"/>',
 phone:'<path d="m5 3 4 4-2 3a16 16 0 0 0 7 7l3-2 4 4-2 3C10 23 1 14 2 5l3-2Z"/>',
 grid:'<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/>',
 orders:'<rect x="5" y="4" width="14" height="18" rx="2"/><path d="M9 2h6v4H9zM9 11h6m-6 5h6"/>',
 cake:'<path d="M3 12h18v9H3zM3 16c2-4 4 4 6 0s4 4 6 0 4 4 6 0M6 12V8h12v4M12 8V5m0-4c-3 3 3 3 0 0Z"/>',
 wallet:'<path d="M20 7H4a2 2 0 0 1 0-4h14v4M4 7v14h17V7M21 12h-6v5h6"/><path d="M17 14.5h1"/>',
 chart:'<path d="M3 3v18h18M7 16v-4m5 4V8m5 8V5"/>',
 users:'<circle cx="9" cy="8" r="3"/><path d="M2 21v-3a7 7 0 0 1 14 0v3M16 5a3 3 0 0 1 0 6m3 3a6 6 0 0 1 3 5v2"/>',
 logout:'<path d="M9 4H3v16h6M10 12h12m-5-5 5 5-5 5"/>',
 menu:'<path d="M4 6h16M4 12h16M4 18h16"/>',trash:'<path d="M3 6h18M9 6V3h6v3M5 6l1 15h12l1-15M10 10v7m4-7v7"/>',
 edit:'<path d="m16 3 5 5-12 12-6 1 1-6L16 3Zm-2 2 5 5"/>',
 shield:'<path d="m12 2 8 4v6c0 5-8 10-8 10S4 17 4 12V6l8-4Z"/><path d="m8 12 3 3 5-6"/>',
 leaf:'<path d="M20 3C7 0 1 7 5 15s17 7 15-12ZM5 19 16 8"/>',
 bell:'<path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M9 21h6"/>'
};
export const icon=name=>`<svg class="icon" viewBox="0 0 24 24" aria-hidden="true">${paths[name]||paths.box}</svg>`;
export const webURL=new URL('../',import.meta.url).href;
export const desktopURL=new URL('../../Desktop/',import.meta.url).href;
export function brand(){return `<a class="brand" href="${webURL}#home" aria-label="LÒ VI SÓNG, trang chủ"><svg class="brand-mark" viewBox="0 0 48 48" aria-hidden="true"><path d="M7 12h34v25H7V12Zm4 25v4m26-4v4M12 17h19v15H12V17Zm24 2v2m0 7v2M15 7c-2-2 2-3 0-5m8 5c-2-2 2-3 0-5m8 5c-2-2 2-3 0-5"/></svg><div><div class="brand-name">LÒ VI SÓNG<span style="font-size:15px;letter-spacing:0">.</span></div><div class="brand-sub">BAKERY & SWEET MOMENTS</div></div></a>`}
export const badge=status=>`<span class="pill ${statuses[status]?.[1]||'gray'}">${esc(statuses[status]?.[0]||status)}</span>`;
export function productCard(p){const qty=available(p);return `<article class="product-card"><div class="product-visual"><a href="#product/${p.id}" aria-label="Xem ${esc(p.name)}"><img src="${image(p.image)}" alt="${esc(p.name)}" width="400" height="380" loading="lazy"></a><span class="product-badge">${qty>0?esc(p.badge||'Bánh Lò Vi Sóng'):'Hết hàng'}</span></div><div class="product-info"><p class="product-category">${esc(p.category)}</p><h3><a href="#product/${p.id}">${esc(p.name)}</a></h3><div class="flex between"><div><span class="price">${money(p.price)}</span><p class="product-meta">${qty>0?'Còn '+qty+' bánh':'Hẹn bạn mẻ bánh sau'}</p></div><button class="add-button" data-action="cart-add" data-id="${p.id}" aria-label="Thêm ${esc(p.name)} vào giỏ" ${qty<1?'disabled':''}>${icon('plus')}</button></div></div></article>`}
export function field(label,name,value='',options={}){return `<div class="form-field ${options.full?'full':''}"><label for="${name}">${label}${options.required?' <span aria-hidden="true">*</span>':''}</label>${options.textarea?`<textarea id="${name}" name="${name}" maxlength="${options.max||255}">${esc(value)}</textarea>`:`<input id="${name}" name="${name}" type="${options.type||'text'}" value="${esc(value)}" ${options.required?'required':''} ${options.min!==undefined?'min="'+options.min+'"':''} ${options.step?'step="'+options.step+'"':''} ${options.max?'maxlength="'+options.max+'"':''} ${options.pattern?'pattern="'+options.pattern+'"':''} ${options.autocomplete?'autocomplete="'+options.autocomplete+'"':''} ${options.placeholder?'placeholder="'+esc(options.placeholder)+'"':''}>`}${options.hint?`<small>${options.hint}</small>`:''}</div>`}
export const empty=(title,text,href='#menu',label='Khám phá menu')=>`<section class="empty" aria-label="${esc(title)}"><span class="empty-illustration" aria-hidden="true">${icon('bag')}</span><h2>${esc(title)}</h2><p class="muted">${esc(text)}</p><a class="btn" href="${href}">${esc(label)}${icon('arrow')}</a></section>`;
export function timeline(o){const steps=['CHO_XAC_NHAN','DA_XAC_NHAN','DANG_LAM','DANG_GIAO','HOAN_THANH'];let index=steps.indexOf(o.status);if(o.status==='GIAO_THAT_BAI')index=3;if(index<0)return `<p class="notice">${badge(o.status)} ${esc(o.history.at(-1)?.note||'')}</p>`;return `<div class="timeline" aria-label="Tiến trình đơn hàng">${steps.map((s,i)=>`<div class="timeline-step ${i<=index?'done':''}"><span class="timeline-dot">${i<index?icon('check'):i+1}</span>${statuses[s][0]}</div>`).join('')}</div>`}
export const history=o=>o.history.map(h=>`<div class="history-row">${badge(h.status)}<small>${shortTime(h.at)} · ${esc(h.note||'Cập nhật trạng thái đơn.')}</small></div>`).join('');
export function quantity(id,qty){return `<div class="quantity"><button data-action="cart-minus" data-id="${id}" aria-label="Giảm số lượng" ${qty<=1?'disabled':''}>${icon('minus')}</button><span aria-label="Số lượng ${qty}">${qty}</span><button data-action="cart-plus" data-id="${id}" aria-label="Tăng số lượng">${icon('plus')}</button></div>`}
export function stat(label,value,detail,ico){return `<div class="stat">${icon(ico)}<div class="stat-label">${label}</div><strong>${value}</strong><small>${detail}</small></div>`}
export function table(head,rows){return `<div class="table-wrap"><table><thead><tr>${head.map(h=>`<th scope="col">${h}</th>`).join('')}</tr></thead><tbody>${rows.length?rows.join(''):`<tr><td colspan="${head.length}" class="center muted">Chưa có dữ liệu phù hợp.</td></tr>`}</tbody></table></div>`}
export function formError(form,error){let box=form.querySelector('[data-form-error]');if(!box){box=document.createElement('p');box.className='error';box.setAttribute('data-form-error','');box.setAttribute('role','alert');box.tabIndex=-1;form.prepend(box)}box.textContent=error.message||String(error);box.focus()}
let lastFocus;
export function modal(title,body){const d=document.querySelector('#modal');lastFocus=document.activeElement;d.innerHTML=`<div class="modal-header"><h2 id="modal-title">${title}</h2><button class="icon-btn" data-action="close-modal" aria-label="Đóng hộp thoại">${icon('close')}</button></div><div class="modal-body">${body}</div>`;if(!d.open)d.showModal();queueMicrotask(()=>d.querySelector('input,select,textarea,button')?.focus())}
export function closeModal(){document.querySelector('#modal').close();if(lastFocus?.isConnected)lastFocus.focus()}
let toastTimer;
export function toast(text){const el=document.querySelector('#toast');clearTimeout(toastTimer);el.textContent=text;el.classList.add('show');toastTimer=setTimeout(()=>el.classList.remove('show'),4000)}
