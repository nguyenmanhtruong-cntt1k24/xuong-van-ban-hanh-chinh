/* Shared plain-text field scanner. No evaluation or HTML parsing of templates. */
(function (root) {
  'use strict';
  const clean = text => text.replace(/[*`#]/g, '').replace(/^\s*[-+>]\s*/, '').replace(/\s+/g, ' ').trim();
  const norm = text => clean(text).normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/gi, 'd').toLowerCase();
  const blank = '(?:\\.{3,}|_{3,}|…+)';
  const pattern = new RegExp('\\{\\{[^{}\\n]{0,180}\\}\\}|\\[\\[[^\\]\\n]{0,180}\\]\\]|<<[^<>\\n]{0,180}>>|\\[[^\\]\\n]{0,180}\\]|<[^<>\\n]{0,180}>|\\{[^{}\\n]{0,180}\\}|\\([^()\\n]{0,180}\\)|"[^"\\n]{0,180}"|\x27[^\x27\\n]{0,180}\x27|“[^”\\n]{0,180}”|‘[^’\\n]{0,180}’|' + blank + '(?:[ \\t]*\\/[ \\t]*' + blank + '){2}|' + blank, 'g');
  const namedPattern = /^(?:ho(?:\s+va)?\s+ten|ten(?:\s|$)|ngay(?:\s|\/|$)|thang(?:\s|\/|$)|nam sinh|dia chi|dia danh|so dien thoai|dien thoai|email|chuc vu|bo phan|phong ban|don vi|co quan|ly do|noi dung|nguoi(?:\s|$)|thoi gian|dia diem|muc luong|so (?:tien|tai khoan|cccd|cmnd)|ma so|can cu|nhap(?:\s|$)|dien(?:\s|$))/;

  function inner(token) {
    if (/^(?:\{\{|\[\[|<<)/.test(token)) return token.slice(2,-2).trim();
    return token.slice(1,-1).trim();
  }

  function validRules(text, rules) {
    let end = -1;
    return (Array.isArray(rules) ? rules : []).filter(r => r && Number.isInteger(r.start) && Number.isInteger(r.end) && r.start >= 0 && r.end > r.start && r.end <= text.length && text.slice(r.start,r.end) === r.token && ['field','text'].includes(r.mode) && typeof r.label === 'string' && r.label.trim() && r.label.length <= 180).sort((a,b)=>a.start-b.start).filter(r=>{if(r.start<end)return false;end=r.end;return true;});
  }

  // Keep decisions attached when text is inserted before them; discard a decision
  // when its own source is edited, rather than applying it to unrelated text.
  function rebaseRules(before, after, rules) {
    let start=0,end=before.length,newEnd=after.length;
    while(start<end && start<newEnd && before[start]===after[start])start++;
    while(end>start && newEnd>start && before[end-1]===after[newEnd-1]){end--;newEnd--;}
    const delta=newEnd-end;
    return validRules(before,rules).flatMap(r=>r.end<=start?[{...r}]:r.start>=end?[{...r,start:r.start+delta,end:r.end+delta}]:[]);
  }

  function inferLabel(text, start, end) {
    const lineStart = text.lastIndexOf('\n', start - 1) + 1;
    const lineEnd = text.indexOf('\n', end);
    const line = text.slice(lineStart, lineEnd < 0 ? text.length : lineEnd);
    let before = clean(text.slice(lineStart, start));
    const after = clean(text.slice(end, lineEnd < 0 ? text.length : lineEnd));
    const lineNumber = text.slice(0, start).split('\n').length;
    // Markdown rules, table separator rows and leaders without a label aren't fields.
    if (/^\s*\|?\s*:?-{3,}:?\s*(?:\|\s*:?-{3,}:?\s*)*\|?\s*$/.test(line) || /^\s*(?:[-*_]\s*){3,}$/.test(line)) return null;
    if (!before) {
      const previous = text.slice(0, lineStart).trimEnd().split('\n').pop() || '';
      const continuation = clean(previous).match(/^(.{1,100}:)\s*[.…_\s]*$/);
      if (continuation) before = continuation[1];
      else if (/^,?\s*ngày\b/iu.test(after)) return {label:'Địa danh', uncertain:false};
      else if (line.trim().replace(/[.…_\s]/g, '') === '') return {label:`Nội dung (dòng ${lineNumber})`, uncertain:true};
    }
    const context = norm(before);
    const last = context.split(/[:;|]/).pop().trim();
    if (/\bden ngay\s*$/.test(context)) return {label:'Ngày kết thúc', uncertain:false};
    if (/\btu ngay\s*$/.test(context)) return {label:'Ngày bắt đầu', uncertain:false};
    if (/\bngay\s*$/.test(last)) return {label:'Ngày lập đơn', uncertain:false};
    if (/\bthang\s*$/.test(last)) return {label:'Tháng lập đơn', uncertain:false};
    if (/\bnam\s*$/.test(last)) return {label:'Năm lập đơn', uncertain:false};
    const label = before.split(/[:;|]/).filter(x => x.trim()).pop()?.trim() || '';
    const name = norm(label);
    if (/^(toi ten la|ho va ten|ho ten|ten nguoi lam don)$/.test(name)) return {label:'Họ tên', uncertain:false};
    if (/^(bo phan(?:\s*\/\s*phong ban)?|phong ban)$/.test(name)) return {label:'Bộ phận/Phòng ban', uncertain:false};
    if (/^chuc vu$/.test(name)) return {label:'Chức vụ', uncertain:false};
    if (/dong kinh gui/.test(context)) return {label:'Người đồng nhận đơn', uncertain:false};
    if (/kinh gui/.test(context)) return {label:'Người nhận đơn', uncertain:false};
    // Use the label before ':' even when a fixed prefix follows it.
    const colon = before.lastIndexOf(':');
    const named = colon >= 0 ? before.slice(0, colon).split(/[:;|]/).pop().trim() : '';
    if (named && named.length <= 100) return {label:named, uncertain:false};
    if (before && !/^(?:\.{6,}|_{3,}|…{2,})$/.test(text.slice(start, end))) return null;
    if (label && label.length <= 90 && !/[.…_]{3}/.test(label)) return {label, uncertain:true};
    return {label:`Nội dung (dòng ${lineNumber})`, uncertain:true};
  }

  function parse(value, {infer = true, rules = []} = {}) {
    const text = String(value || ''), tokens = [], fields = [], byKey = new Map(), occurrences = new Map();
    const decisions = validRules(text,rules);
    const matches = [...text.matchAll(pattern)].map(m=>({token:m[0],start:m.index,end:m.index+m[0].length})).filter(m=>!decisions.some(r=>m.start<r.end && m.end>r.start));
    matches.push(...decisions.filter(r=>r.mode==='field').map(r=>({...r,manual:true})));
    matches.sort((a,b)=>a.start-b.start);
    const reserved = new Set(matches.filter(m=>m.manual || /^[\[<{]/.test(m.token)).map(m=>m.manual?m.label:m.token==='{{dv}}'?'Cơ quan ban hành':m.token==='{{bp}}'?'Đơn vị soạn thảo':inner(m.token)));
    for (const match of matches) {
      const {token,start,end} = match;
      let explicit = !!match.manual || /^[\[<{]/.test(token), label, uncertain = false;
      if (match.manual) label = match.label.trim();
      else if (explicit) {
        label = token === '{{dv}}' ? 'Cơ quan ban hành' : token === '{{bp}}' ? 'Đơn vị soạn thảo' : inner(token);
        // Do not mistake real HTML, Markdown links, or citations for placeholders.
        if (token.startsWith('<') && (/^\/?(?:a|b|i|p|br|hr|div|span|strong|em|script|style|input|table|tr|td|th|h[1-6]|img|ul|li|ol|!--)(?:\s|\/|$)/i.test(label) || /[=<>]/.test(label))) continue;
        if (token.startsWith('[') && (/^[\d\s,;–-]+$/.test(label) || text[end]==='(')) continue;
        if (!label) {
          if (!infer || !/:\s*$/.test(text.slice(text.lastIndexOf('\n',start-1)+1,start).trim())) continue;
          const info=inferLabel(text,start,end);if(!info)continue;
          ({label}=info);explicit=false;uncertain=true;
        }
      } else if (/^[\("'“‘]/.test(token)) {
        if (!infer) continue;
        label = inner(token);
        if (label) {
          if (!namedPattern.test(norm(label)) || label.length>100 || /[.!?;]/.test(label) || /^(?:theo|quy dinh|ten goi|noi dung tren)\b/.test(norm(label))) continue;
          explicit = true;uncertain = true;
        } else {
          const before=text.slice(text.lastIndexOf('\n',start-1)+1,start).trim();
          if (!/:\s*$/.test(before)) continue;
          const info=inferLabel(text,start,end);if(!info)continue;
          ({label}=info);uncertain=true;
        }
      } else {
        if (!infer) continue;
        // Ignore numeric punctuation such as 1...5 and ellipses terminating prose.
        if (/\d/.test(text[start - 1] || '') && /\d/.test(text[end] || '')) continue;
        const info = inferLabel(text, start, end);
        if (!info) continue;
        ({label, uncertain} = info);
      }
      let key = label;
      if (!explicit) {
        if (reserved.has(label)) label += ' · ô trống';
        const count = (occurrences.get(label) || 0) + 1;
        occurrences.set(label, count);
        key = count === 1 ? label : `${label} (${count})`;
        // Inferred occurrences never alias a named explicit field.
        while (byKey.has(key)) key += ' · ô riêng';
      }
      const field = {key, label:key, token, start, end, explicit, uncertain, manual:!!match.manual};
      tokens.push(field);
      if (!byKey.has(key)) {byKey.set(key, field);fields.push(field);}
    }
    return {text, tokens, fields, ignored:decisions.filter(r=>r.mode==='text')};
  }

  function fill(model, values = {}) {
    let text = '', cursor = 0;
    const ranges = [];
    for (const field of model.tokens) {
      text += model.text.slice(cursor, field.start);
      const value = Object.prototype.hasOwnProperty.call(values, field.key) && typeof values[field.key] === 'string' && values[field.key] ? values[field.key] : field.token;
      ranges.push({key:field.key, start:text.length, end:text.length + value.length, token:field.token});
      text += value;cursor = field.end;
    }
    return {text:text + model.text.slice(cursor), ranges};
  }

  function blockText(b) {
    if (b.k === 'head') return [...['l1','l2'].flatMap(k => b[k] || []), ...(b.nq ? [] : [b.r1 || 'CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM',b.r2 || 'Độc lập - Tự do - Hạnh phúc']), ...['no','vv','mk','dt'].flatMap(k => b[k] || [])].filter(Boolean).join('\n');
    if (b.k === 'table') return (b.rows || []).map(row => row.join(' | ')).join('\n');
    if (b.k === 'sign') return [...(b.left || []), ...(b.right || [])].filter(x => x !== '__gap__').join('\n');
    if (b.k === 'copy') return ['org','no','nn','form','dt','sig'].flatMap(k => b[k] || []).filter(x => x !== '__gap__').join('\n');
    return b.t || '';
  }

  function recover(model, values, text) {
    const original = fill(model, values);
    if (original.text === text) return original.ranges;
    // Old drafts have no offsets. Attach only an unchanged field with unique
    // surrounding source text; never rebuild/overwrite a manually edited draft.
    const recovered = [];
    for (const range of original.ranges) {
      const left = original.text.slice(Math.max(0, range.start - 32), range.start);
      const right = original.text.slice(range.end, range.end + 32);
      const value = original.text.slice(range.start, range.end);
      const context = left + value + right;
      const index = text.indexOf(context);
      if (index < 0 || text.indexOf(context, index + 1) >= 0) continue;
      recovered.push({...range, start:index + left.length, end:index + left.length + value.length});
    }
    return recovered.sort((a, b) => a.start - b.start);
  }

  function source(item) {
    const blocks = JSON.parse(JSON.stringify(item.preview || []));
    const head = blocks.find(b => b.k === 'head');
    if (head) head.l2 = '{{dv}}';
    const bodyModel = parse(item.body || '', {infer:!blocks.length, rules:item.fieldRules});
    const model = blocks.length ? parse(blocks.map(blockText).filter(Boolean).join('\n\n'), {infer:false}) : bodyModel;
    const fields = [...model.fields];
    if (blocks.length) for (const field of bodyModel.fields) if (!fields.some(f => f.key === field.key)) fields.push({...field, promptOnly:true});
    return {blocks, model, bodyModel, fields};
  }

  const api = {parse, fill, source, blockText, recover, validRules, rebaseRules};
  root.templateFields = api;
  if (typeof module === 'object' && module.exports) module.exports = api;
})(typeof window === 'object' ? window : globalThis);
