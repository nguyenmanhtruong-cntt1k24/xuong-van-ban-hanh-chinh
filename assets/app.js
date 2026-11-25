
(function(){
  const LIB = JSON.parse(document.getElementById('data').textContent);
  const LEVELS = [["LD","Lãnh đạo ký ban hành"],["CV","Chuyên viên soạn thảo"],["KS","Người kiểm tra văn bản"],["VT","Văn thư, lưu trữ"],["GV","Giảng viên, người bồi dưỡng"]];
  const LVNAME = Object.fromEntries(LEVELS);
  const CATS = [];
  LIB.forEach(p => { if (!CATS.includes(p.cat)) CATS.push(p.cat); });
  const SECS = ["VAI TRÒ VÀ NHIỆM VỤ","THÔNG TIN ĐẦU VÀO","CÁCH LÀM","SẢN PHẨM VÀ ĐỊNH DẠNG","THỂ THỨC BẮT BUỘC","YÊU CẦU CHUNG","KIỂM TRA TRƯỚC KHI TRẢ KẾT QUẢ","--- DỮ LIỆU ---"];

  const store = {
    get(k, d){ try { const v = localStorage.getItem('stpnd30.practice.'+k); return v === null ? d : JSON.parse(v); } catch(e){ return d; } },
    set(k, v){ try { localStorage.setItem('stpnd30.practice.'+k, JSON.stringify(v)); } catch(e){} }
  };
  const state = { level: store.get('level',''), cat: "", q: "", onlyFav: false, open: null,  pv: null,
    unit: store.get('unit',''), field: store.get('field',''), fav: new Set(store.get('fav',[])) };
  if (state.level && !LVNAME[state.level]) state.level = '';

  const $ = s => document.querySelector(s);
  const esc = s => String(s).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));

  $('#facts').innerHTML = `<span class="fact"><b>${LIB.length}</b> câu lệnh</span><span class="fact"><b>${LEVELS.length}</b> vai trò · <b>${CATS.length}</b> mảng việc</span><span class="fact">Dùng với <b>Claude · ChatGPT · Gemini</b></span>`;
  $('#unit').value = state.unit; $('#field').value = state.field;


  function phx(t){ return esc(t).replace(/\[([^\]]+)\]/g, '<span class="ph">[$1]</span>'); }
  function renderPaper(blocks){
    if (!Array.isArray(blocks) || !blocks.length) return '';
    const out = blocks.map(b => {
      const t = b.t || '';
      switch(b.k){
        case 'head': return `<div class="hd"><div>${b.l1?`<div class="l1">${phx(b.l1)}</div>`:''}<div class="l2"><span class="iw">${phx(b.l2||'')}<span class="rule org"></span></span></div>${b.no?[].concat(b.no).map((x,i)=>`<div class="no"${i?' style="margin-top:0"':''}>${phx(x)}</div>`).join(''):''}${b.vv?`<div class="vv">${phx(b.vv)}</div>`:''}${b.mk?[].concat(b.mk).map(x=>`<div class="mk"><span>${phx(x)}</span></div>`).join(''):''}</div><div>${b.nq?'':`<div class="r1">${phx(b.r1||'CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM')}</div><div class="r2"><span class="iw">${phx(b.r2||'Độc lập - Tự do - Hạnh phúc')}<span class="rule tn"></span></span></div>`}${b.dt?`<div class="dt">${phx(b.dt)}</div>`:''}</div></div>`;
        case 'title': return `<div class="tt">${phx(t)}</div>`;
        case 'c': return `<div class="ct">${phx(t)}</div>`;
        case 'cb': return `<div class="ct b">${phx(t)}</div>`;
        case 'ci': return `<div class="ct i">${phx(t)}</div>`;
        case 'h': return `<div class="h">${phx(t)}</div>`;
        case 'hl': return `<div class="h left">${phx(t)}</div>`;
        case 'p': return `<p class="pp">${phx(t)}</p>`;
        case 'l': return `<p class="pl">${phx(t)}</p>`;
        case 'table': { const r = b.rows||[]; return `<table>${r.map((row,i)=>`<tr>${row.map(c=> i===0?`<th>${phx(String(c))}</th>`:`<td>${phx(String(c))}</td>`).join('')}</tr>`).join('')}</table>`; }
        case 'sign': return `<div class="sg"><div class="l${(b.left||[])[0]&&/:\s*$/.test(b.left[0])?'':' r'}">${(b.left||[]).map((x,i)=> x==='__gap__'?'<div class="gap"></div>': (i===0&&/:\s*$/.test(x))?`<b>${phx(x)}</b>`:(/^[A-ZĐÀ-Ỹ .\-\/]+$/.test(x)?`<b>${phx(x)}</b>`:`<div>${phx(x)}</div>`)).join('')}</div><div class="r">${(b.right||[]).map(x=> x==='__gap__'?'<div class="gap"></div>': (/^[A-ZĐÀ-Ỹ .\-\/]+$/.test(x)?`<b>${phx(x)}</b>`:`<div>${phx(x)}</div>`)).join('')}</div></div>`;
        case 'copy': { const L=(b.nn||[]).map((x,i)=> i===0?`<b>${phx(x)}</b>`:`<div>${phx(x)}</div>`).join(''); const R=(b.sig||[]).map(x=> x==='__gap__'?'<div class="gap"></div>':(/^[A-ZĐÀ-Ỹ .\-\/]+$/.test(x)?`<b>${phx(x)}</b>`:`<div>${phx(x)}</div>`)).join(''); return `<div class="hr"></div><div class="cp"><div class="cl"><div class="l2"><span class="iw">${phx(b.org||'')}<span class="rule org"></span></span></div><div class="no">${phx(b.no||'')}</div><div class="cn">${L}</div></div><div class="cr"><div class="fm">${phx(b.form||'')}</div><div class="dt">${phx(b.dt||'')}</div><div class="cs">${R}</div></div></div>`; }
        case 'hr': return `<div class="hr"></div>`;
        case 'box': return `<div class="bx"><span>${phx(t)}</span></div>`;
        case 'note': return `<div class="nt">${phx(t)}</div>`;
        default: return `<p class="pl">${phx(t)}</p>`;
      }
    }).join('');
    return `<div class="paper-wrap"><p class="paper-note">Bản xem trước minh họa bố cục sản phẩm câu lệnh tạo ra. Bố cục theo Phụ lục I và mẫu tại Phụ lục III Nghị định 30/2020/NĐ-CP, rút gọn để xem trên màn hình; chữ xanh là chỗ cần điền.</p><div class="paper">${out}</div></div>`;
  }
  function fillPlain(body){
    return body.replace(/\{\{dv\}\}/g, state.unit.trim() || '[TÊN CƠ QUAN BAN HÀNH]')
               .replace(/\{\{bp\}\}/g, state.field.trim() || '[ĐƠN VỊ SOẠN THẢO]');
  }
  function fillHtml(body){
    let h = esc(body);
    const u = state.unit.trim(), f = state.field.trim();
    h = h.replace(/\{\{dv\}\}/g, u ? '\u0001'+esc(u)+'\u0002' : '[TÊN CƠ QUAN BAN HÀNH]')
         .replace(/\{\{bp\}\}/g, f ? '\u0001'+esc(f)+'\u0002' : '[ĐƠN VỊ SOẠN THẢO]');
    h = h.replace(/\[[^\]\n\u0001\u0002]{1,160}\]/g, m => '<mark class="ph">'+m+'</mark>');
    h = h.replace(/\u0001/g,'<mark class="fill">').replace(/\u0002/g,'</mark>');
    h = h.split('\n').map(line => SECS.includes(line.trim()) ? '<span class="sec">'+line+'</span>' : line).join('\n');
    return h;
  }

  const inLevel = p => !state.level || p.levels.includes(state.level);
  function renderLevels(){
    const items = [["", "Tất cả vai trò"], ...LEVELS];
    $('#roles').innerHTML = items.map(([v,n]) => {
      const c = v ? LIB.filter(p => p.levels.includes(v)).length : LIB.length;
      return `<button class="chip" type="button" aria-pressed="${v===state.level}" data-v="${v}">${esc(n)}<small>${c}</small></button>`;
    }).join('');
    $('#roles').querySelectorAll('button').forEach(b => b.onclick = () => {
      state.level = b.dataset.v; store.set('level', state.level); state.open = null;
      if (state.cat && !LIB.some(p => inLevel(p) && p.cat === state.cat)) state.cat = "";
      renderLevels(); renderCats(); renderCards();
    });
  }
  function renderCats(){
    const items = ["", ...CATS.filter(c => LIB.some(p => inLevel(p) && p.cat === c))];
    $('#tasks').innerHTML = items.map(c => {
      const n = LIB.filter(p => inLevel(p) && (!c || p.cat === c)).length;
      return `<button class="chip" type="button" aria-pressed="${c===state.cat}" data-v="${esc(c)}">${c ? esc(c) : 'Tất cả mảng việc'}<small>${n}</small></button>`;
    }).join('');
    $('#tasks').querySelectorAll('button').forEach(b => b.onclick = () => { state.cat = b.dataset.v; state.open = null; renderCats(); renderCards(); });
  }

  const starSvg = '<svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 3.5l2.6 5.3 5.9.9-4.3 4.1 1 5.8L12 16.9l-5.2 2.7 1-5.8-4.3-4.1 5.9-.9z" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linejoin="round"/></svg>';
  const lvTags = p => p.levels.length === LEVELS.length ? '<span class="lv all">Mọi vai trò</span>' : p.levels.map(l => `<span class="lv lv-${l}">${LVNAME[l]}</span>`).join('');

  function matches(){
    const q = state.q.trim().toLocaleLowerCase('vi');
    return LIB.filter(p => inLevel(p) && (!state.cat || p.cat === state.cat) &&
      (!state.onlyFav || state.fav.has(p.id)) &&
      (!q || (p.id+' '+p.title+' '+p.summary+' '+p.cat+' '+p.body).toLocaleLowerCase('vi').includes(q)));
  }
  function renderCards(){
    const m = matches();
    $('#count').textContent = `Hiển thị ${m.length} / ${LIB.length} câu lệnh`;
    const lv = state.level ? LVNAME[state.level] : '';
    $('#listTitle').textContent = (state.cat || 'Danh mục câu lệnh') + (lv ? ' · ' + lv : '');
    if (!m.length){
      $('#cards').innerHTML = `<div class="empty">${state.onlyFav && !state.fav.size ? 'Chưa có câu lệnh nào được đánh dấu. Bấm ngôi sao trên thẻ câu lệnh để lưu những câu hay dùng.' : 'Không có câu lệnh khớp bộ lọc. Thử từ khóa khác hoặc chọn "Tất cả".'}</div>`;
      return;
    }
    $('#cards').innerHTML = m.map(p => {
      const open = state.open === p.id, fav = state.fav.has(p.id), pv = state.pv === p.id;
      return `<article class="card${open?' open':''}${pv?' pvopen':''}" id="${p.id}">
        <div class="meta"><span class="code">${p.id}</span><span class="tag">${esc(p.cat)}</span>${lvTags(p)}
          <button class="star" type="button" data-fav="${p.id}" aria-pressed="${fav}" aria-label="${fav?'Bỏ đánh dấu':'Đánh dấu'} ${p.id}" title="${fav?'Bỏ đánh dấu':'Đánh dấu câu lệnh hay dùng'}">${starSvg}</button></div>
        <h3>${esc(p.title)}</h3>
        <p class="summary">${esc(p.summary)}</p>
        <div class="tools">Dùng tốt với <b>${esc(p.tools)}</b></div>
        ${open ? `<pre class="prompt" tabindex="0">${fillHtml(p.body)}</pre>` : ''}
        ${pv ? renderPaper(p.preview) : ''}
        <div class="actions"><button class="btn primary" type="button" data-compose="${p.id}">Soạn văn bản</button>
          <button class="btn primary" type="button" data-copy="${p.id}">Sao chép câu lệnh</button>
          <button class="btn" type="button" data-open="${p.id}" aria-expanded="${open}">${open?'Thu gọn câu lệnh':'Xem câu lệnh đầy đủ'}</button>
          ${p.preview ? `<button class="btn" type="button" data-pv="${p.id}" aria-expanded="${pv}">${pv?'Ẩn mẫu':'Xem trước mẫu'}</button>` : ''}
        </div></article>`;
    }).join('');
  }

  function toast(t){ const el = $('#toast'); el.textContent = t; el.classList.add('show'); clearTimeout(toast.t); toast.t = setTimeout(()=>el.classList.remove('show'), 2200); }
  function fallbackCopy(text){
    const ta = document.createElement('textarea'); ta.value = text; ta.setAttribute('readonly','');
    ta.style.position='fixed'; ta.style.top='0'; ta.style.left='0'; ta.style.opacity='0';
    document.body.appendChild(ta); ta.select();
    let ok = false; try { ok = document.execCommand('copy'); } catch(e){}
    document.body.removeChild(ta); return ok;
  }

  $('#cards').addEventListener('click', e => {
    const c = e.target.closest('[data-copy]'), o = e.target.closest('[data-open]'), f = e.target.closest('[data-fav]'), v = e.target.closest('[data-pv]');
    if (c){
      const p = LIB.find(x => x.id === c.dataset.copy), text = fillPlain(p.body);
      const done = () => toast('Đã sao chép câu lệnh ' + p.id);
      const fail = () => { if (fallbackCopy(text)) done(); else { state.open = p.id; renderCards(); toast('Không sao chép tự động được. Hãy bôi đen phần câu lệnh rồi sao chép.'); } };
      try { navigator.clipboard.writeText(text).then(done, fail); } catch(err){ fail(); }
    } else if (o){
      state.open = state.open === o.dataset.open ? null : o.dataset.open; renderCards();
      const el = document.getElementById(o.dataset.open); if (el && state.open) el.scrollIntoView({block:'nearest'});
    } else if (v){
      state.pv = state.pv === v.dataset.pv ? null : v.dataset.pv; renderCards();
      const el = document.getElementById(v.dataset.pv); if (el && state.pv) el.scrollIntoView({block:'nearest'});
    } else if (f){
      const id = f.dataset.fav; state.fav.has(id) ? state.fav.delete(id) : state.fav.add(id);
      store.set('fav', [...state.fav]); renderCards();
    }
  });
  $('#q').addEventListener('input', e => { state.q = e.target.value; renderCards(); });
  $('#onlyFav').addEventListener('change', e => { state.onlyFav = e.target.checked; renderCards(); });
  ['unit','field'].forEach(k => $('#'+k).addEventListener('input', e => { state[k] = e.target.value; store.set(k, state[k]); if (state.open) renderCards(); }));

  const h = (location.hash || '').slice(1);
  if (LIB.some(p => p.id === h)){ const p = LIB.find(x => x.id === h); state.level = ''; state.cat = p.cat; state.open = h; }
  else if (LVNAME[h]) { state.level = h; }
  renderLevels(); renderCats(); renderCards();
  if (state.open){ const el = document.getElementById(state.open); if (el) el.scrollIntoView({block:'start'}); }
})();
