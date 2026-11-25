(() => {
  'use strict';
  const lib = JSON.parse(document.getElementById('data').textContent);
  const $ = s => document.querySelector(s);
  const esc = s => String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  let item, values={}, blocks=[], draftDirty=false, busy=false;
  const connection={provider:'openai',model:'',key:''};
  const load = key => {try{return JSON.parse(localStorage.getItem(key));}catch{return null;}};
  const save = (key,value) => {try{localStorage.setItem(key,JSON.stringify(value));return true;}catch{return false;}};
  const settings=document.createElement('dialog'); settings.id='settings'; settings.className='studio';
  settings.innerHTML=`<header><h2>Kết nối AI</h2><button class="btn" data-close>Đóng</button></header><div class="settings-body"><p class="muted">API key chỉ giữ trong bộ nhớ của trang, không lưu vào bản nháp hay tệp. Nội dung sẽ được gửi đến nhà cung cấp bạn chọn khi bấm nút AI.</p><label for="provider">Nhà cung cấp</label><select id="provider"><option value="openai">OpenAI</option><option value="gemini">Google Gemini</option></select><label for="model">Tên model trong tài khoản API</label><input id="model" placeholder="Nhập chính xác mã model" autocomplete="off"><label for="api-key">API key</label><input id="api-key" type="password" autocomplete="off"><div class="buttons"><button class="btn primary" id="save-settings">Áp dụng kết nối</button></div><p class="muted">Sử dụng tài khoản API riêng của nhà cung cấp; gói thuê bao ứng dụng trò chuyện không tự cấp quyền API.</p></div>`;
  document.body.append(settings);
  const studio=document.createElement('dialog'); studio.className='studio'; studio.id='studio';
  studio.innerHTML=`<header><div><h2 id="compose-title"></h2><p class="muted" id="compose-code"></p></div><button class="btn" data-close>Đóng</button></header><div class="studio-body"><section><h3>Thông tin văn bản</h3><p class="muted">Điền các chỗ trống của mẫu. Ô chưa điền được giữ nguyên để bạn nhận biết.</p><div id="template-fields"></div><label for="context">Yêu cầu và dữ liệu bổ sung cho AI</label><textarea id="context" rows="5" placeholder="Nội dung công việc, căn cứ đã kiểm chứng, thời gian, danh sách…"></textarea><div class="buttons"><button class="btn primary" id="make-template">Tạo từ mẫu đã điền</button><button class="btn" id="generate">Soạn bằng AI</button></div><p class="muted">Tạo từ mẫu sử dụng bố cục và chỗ trống có sẵn. AI dùng câu lệnh đầy đủ kèm thông tin bạn nhập để viết bản thảo.</p><details><summary>Câu lệnh đã điền</summary><pre id="filled-prompt"></pre></details></section><section><h3>Bản thảo có thể chỉnh sửa</h3><div id="draft-source" class="muted"></div><textarea id="draft" aria-label="Nội dung bản thảo" placeholder="Tạo từ mẫu hoặc soạn bằng AI, sau đó chỉnh sửa tại đây."></textarea><div class="buttons"><button class="btn primary" id="download">Tải Word (.docx)</button><button class="btn" id="save-draft">Lưu bản nháp</button><button class="btn" id="check">Kiểm tra ô trống</button><button class="btn" id="review-ai">Rà soát bằng AI</button><button class="btn" id="connect-inline">Kết nối AI</button></div><div class="status" id="work-status" role="status" aria-live="polite"></div><div id="check-result"></div><div id="review"></div><details><summary>Xem bố cục mẫu đã điền</summary><div id="filled-paper" class="filled-paper"></div></details><p class="muted">Word từ mẫu giữ bố cục và bảng. Khi chỉnh sửa bản thảo hoặc dùng AI, Word xuất theo nội dung trong ô biên tập, với khổ A4 và phông Times New Roman.</p></section></div>`;
  document.body.append(studio);
  [studio,settings].forEach(d=>d.querySelector('[data-close]').onclick=()=>d.close());
  function status(text,error=false){$('#work-status').textContent=text;$('#work-status').classList.toggle('error',error);}
  function openSettings(){ $('#provider').value=connection.provider;$('#model').value=connection.model;$('#api-key').value=connection.key;settings.showModal(); }
  $('#ai-settings').onclick=openSettings;$('#connect-inline').onclick=openSettings;
  $('#save-settings').onclick=()=>{connection.provider=$('#provider').value;connection.model=$('#model').value.trim();connection.key=$('#api-key').value.trim();$('#api-key').value='';settings.close();if(studio.open)status('Đã áp dụng kết nối. Bạn có thể bấm Soạn bằng AI hoặc Rà soát bằng AI.');};
  const placeholders = obj => {
    const strings=[];
    function walk(v){if(typeof v==='string')strings.push(v);else if(Array.isArray(v))v.forEach(walk);else if(v&&typeof v==='object')Object.values(v).forEach(walk);}
    walk(obj);return [...new Set(strings.flatMap(v=>v.match(/\[[^\]\n]{1,180}\]/g)||[]))];
  };
  const replace = text => String(text).replace(/\{\{dv\}\}/g,values['Cơ quan ban hành']||'[TÊN CƠ QUAN BAN HÀNH]').replace(/\{\{bp\}\}/g,values['Đơn vị soạn thảo']||'[ĐƠN VỊ SOẠN THẢO]').replace(/\[[^\]\n]{1,180}\]/g,m=>values[m.slice(1,-1)]||m);
  function fillObject(o){if(typeof o==='string')return replace(o);if(Array.isArray(o))return o.map(fillObject);if(o&&typeof o==='object')return Object.fromEntries(Object.entries(o).map(([k,v])=>[k,fillObject(v)]));return o;}
  function prompt(){return replace(item.body)+'\n\nTHÔNG TIN ĐÃ ĐIỀN:\n'+Object.entries(values).filter(([,v])=>v).map(([k,v])=>k+': '+v).join('\n')+'\n\nDỮ LIỆU BỔ SUNG:\n'+$('#context').value;}
  function blockText(b){if(b.k==='head')return [...['l1','l2'].flatMap(k=>b[k]||[]),...(b.nq?[]:[b.r1||'CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM',b.r2||'Độc lập - Tự do - Hạnh phúc']),...['no','vv','mk','dt'].flatMap(k=>b[k]||[])].filter(Boolean).join('\n');if(b.k==='table')return(b.rows||[]).map(row=>row.join(' | ')).join('\n');if(b.k==='sign')return [...(b.left||[]),...(b.right||[])].filter(x=>x!=='__gap__').join('\n');if(b.k==='copy')return ['org','no','nn','form','dt','sig'].flatMap(k=>b[k]||[]).filter(x=>x!=='__gap__').join('\n');return b.t||'';}
  function renderPaper(){ $('#filled-paper').innerHTML=blocks.length?'<div class="paper">'+blocks.map(b=>b.k==='table'?'<table>'+b.rows.map(row=>'<tr>'+row.map(c=>'<td>'+esc(c)+'</td>').join('')+'</tr>').join('')+'</table>':'<p style="white-space:pre-wrap">'+esc(blockText(b))+'</p>').join('')+'</div>':''; }
  function refreshPrompt(){$('#filled-prompt').textContent=prompt();}
  function open(id){
    item=lib.find(p=>p.id===id); if(!item)return;
    const saved=load('workbench.draft.'+id);
    values=saved?.values||{'Cơ quan ban hành':$('#unit').value,'Đơn vị soạn thảo':$('#field').value};
    const keys=['Cơ quan ban hành','Đơn vị soạn thảo',...placeholders(item.preview||[]).map(s=>s.slice(1,-1))];
    $('#compose-title').textContent=item.title;$('#compose-code').textContent=item.id+' · '+item.cat;
    $('#template-fields').innerHTML=[...new Set(keys)].map((key,i)=>`<label for="var-${i}">${esc(key)}</label><input id="var-${i}" data-key="${esc(key)}" value="${esc(values[key]||'')}" autocomplete="off">`).join('');
    $('#context').value=saved?.context||'';$('#draft').value=saved?.text||'';draftDirty=saved?.dirty??true;blocks=saved?.blocks||[];
    $('#draft-source').textContent=saved?'Bản nháp đã khôi phục từ trình duyệt này.':'Chưa tạo bản thảo.';
    $('#review').textContent='';$('#check-result').textContent='';status('');renderPaper();refreshPrompt();studio.showModal();
  }
  document.addEventListener('click',e=>{const b=e.target.closest('[data-compose]');if(b)open(b.dataset.compose);});
  $('#template-fields').addEventListener('input',e=>{if(e.target.dataset.key){values[e.target.dataset.key]=e.target.value;refreshPrompt();}});
  $('#context').oninput=refreshPrompt;
  $('#draft').oninput=()=>{draftDirty=true;$('#draft-source').textContent='Bản thảo đã chỉnh sửa — Word sẽ dùng nội dung biên tập.';};
  $('#make-template').onclick=()=>{
    if($('#draft').value.trim()&&!confirm('Thay nội dung bản thảo hiện tại bằng mẫu đã điền?'))return;
    blocks=fillObject(item.preview||[]);
    const head=blocks.find(b=>b.k==='head');
    if(head&&values['Cơ quan ban hành']?.trim())head.l2=values['Cơ quan ban hành'].trim();
    if(!blocks.length){status('Mẫu này chưa có bố cục văn bản. Hãy nhập bản thảo hoặc dùng AI.',true);return;}
    $('#draft').value=blocks.map(blockText).filter(Boolean).join('\n\n');draftDirty=false;renderPaper();$('#draft-source').textContent='Bản thảo từ bố cục mẫu. Các chỗ trống cần được bổ sung.';status('Đã tạo mẫu. Kiểm tra nội dung trước khi tải Word.');
  };
  $('#save-draft').onclick=()=>{const ok=save('workbench.draft.'+item.id,{values,text:$('#draft').value,context:$('#context').value,dirty:draftDirty,blocks});status(ok?'Đã lưu bản nháp trên trình duyệt này.':'Không lưu được: bộ nhớ trình duyệt đã đầy hoặc bị chặn.',!ok);};
  $('#check').onclick=()=>{const text=$('#draft').value;if(!text.trim())return status('Chưa có bản thảo để kiểm tra.',true);const missing=[...new Set(text.match(/\[[^\]\n]+\]|\{\{[^}]+\}\}/g)||[])];$('#check-result').className='checks';$('#check-result').textContent=missing.length?'Còn '+missing.length+' ô cần điền: '+missing.join(', '):'Không tìm thấy ô trống dạng [NỘI DUNG] hoặc {{biến}}. Đây là kiểm tra chỗ trống, không phải kết luận về nội dung hay pháp lý.';status('Đã kiểm tra ô trống.');};
  async function request(path,data){const res=await fetch(path,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(data)});if(!res.ok){const body=await res.json().catch(()=>({}));throw Error(body.error||'Yêu cầu thất bại. Hãy kiểm tra máy chủ.');}return res;}
  $('#download').onclick=async()=>{if(!$('#draft').value.trim())return status('Hãy tạo hoặc nhập bản thảo trước.',true);try{const res=await request('/api/export',{text:$('#draft').value,blocks:draftDirty?null:blocks});const url=URL.createObjectURL(await res.blob());const a=document.createElement('a');a.href=url;a.download=item.id+'-van-ban.docx';a.click();setTimeout(()=>URL.revokeObjectURL(url),5000);status('Đã tải file Word.');}catch(e){status(e.message,true);}};
  async function ai(mode){
    if(busy)return;
    if(!connection.key||!connection.model){openSettings();return;}
    if(mode==='review'&&!$('#draft').value.trim())return status('Chưa có bản thảo để rà soát.',true);
    if(mode==='generate'&&$('#draft').value.trim()&&!confirm('AI sẽ thay nội dung bản thảo hiện tại. Tiếp tục?'))return;
    busy=true;$('#generate').disabled=$('#review-ai').disabled=true;const current=item.id;status('Đang chờ AI xử lý…');
    try{const res=await request('/api/ai',{...connection,mode,prompt:mode==='review'?'Yêu cầu gốc:\n'+prompt()+'\n\nBẢN THẢO CẦN RÀ SOÁT:\n'+$('#draft').value:prompt()});const data=await res.json();if(item.id!==current)return;if(mode==='review')$('#review').textContent=data.text;else{$('#draft').value=data.text;draftDirty=true;$('#draft-source').textContent='Bản thảo do AI soạn — cần kiểm tra trước khi sử dụng.';}status(mode==='review'?'Đã nhận góp ý rà soát của AI.':'Đã soạn xong bằng AI.');}catch(e){status(e.message,true);}finally{busy=false;$('#generate').disabled=$('#review-ai').disabled=false;}
  }
  $('#generate').onclick=()=>ai('generate');$('#review-ai').onclick=()=>ai('review');
})();
