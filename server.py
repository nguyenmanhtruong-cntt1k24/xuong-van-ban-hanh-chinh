import io
import json
import sys
import os
import urllib.request
import urllib.error
from pathlib import Path
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / 'vendor'))
from docx import Document
from docx.shared import Cm, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH

PROVIDERS = {
    'openai': 'https://api.openai.com/v1/chat/completions',
    'gemini': 'https://generativelanguage.googleapis.com/v1beta/openai/chat/completions',
}

def make_word(data):
    doc = Document()
    section = doc.sections[0]
    section.page_width, section.page_height = Cm(21), Cm(29.7)
    section.top_margin, section.bottom_margin = Cm(2), Cm(2)
    section.left_margin, section.right_margin = Cm(3), Cm(1.5)
    normal = doc.styles['Normal']
    normal.font.name, normal.font.size = 'Times New Roman', Pt(13)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.15
    blocks = data.get('blocks')
    if blocks:
        for b in blocks:
            k = b.get('k', 'p')
            if k == 'head':
                table = doc.add_table(rows=1, cols=2)
                left = [b.get('l1',''), b.get('l2','')]
                for key in ('no','vv','mk'):
                    v = b.get(key, [])
                    left.extend(v if isinstance(v,list) else [v])
                right = ([] if b.get('nq') else [b.get('r1','CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM'), b.get('r2','Độc lập - Tự do - Hạnh phúc')]) + [b.get('dt','')]
                for cell, lines in zip(table.rows[0].cells, [left,right]):
                    cell.text = '\n'.join(str(x) for x in lines if x)
                    for p in cell.paragraphs: p.alignment = WD_ALIGN_PARAGRAPH.CENTER
            elif k == 'table':
                rows = b.get('rows', [])
                if rows:
                    t = doc.add_table(rows=0, cols=max(map(len,rows)))
                    t.style = 'Table Grid'
                    for row in rows:
                        cells = t.add_row().cells
                        for i,text in enumerate(row): cells[i].text = str(text)
            elif k in ('sign','copy'):
                t = doc.add_table(rows=1, cols=2)
                if k == 'sign': sides = [b.get('left',[]), b.get('right',[])]
                else: sides = [[b.get('org',''),b.get('no','')]+b.get('nn',[]),[b.get('form',''),b.get('dt','')]+b.get('sig',[])]
                for cell,lines in zip(t.rows[0].cells,sides): cell.text = '\n'.join('' if x == '__gap__' else str(x) for x in lines)
            elif k != 'hr':
                p = doc.add_paragraph(str(b.get('t','')))
                if k in ('title','c','cb','ci','h'): p.alignment = WD_ALIGN_PARAGRAPH.CENTER
                for run in p.runs:
                    run.bold = k in ('title','cb','h','hl')
                    run.italic = k in ('ci','note')
    else:
        text = data.get('text','').strip()
        if not text: raise ValueError('Chưa có nội dung để xuất Word.')
        for line in text.splitlines(): doc.add_paragraph(line)
    out = io.BytesIO()
    doc.save(out)
    return out.getvalue()

class Handler(SimpleHTTPRequestHandler):
    def __init__(self, *a, **kw): super().__init__(*a, directory=str(ROOT), **kw)

    def do_GET(self):
        # Chỉ phục vụ tài nguyên giao diện, không lộ mã máy chủ/thư viện.
        from urllib.parse import urlsplit, unquote
        path = unquote(urlsplit(self.path).path)
        target = (ROOT / path.lstrip('/')).resolve()
        if path == '/': return super().do_GET()
        if not target.is_relative_to(ROOT) or not (path == '/index.html' or path.startswith('/assets/')):
            return self.send_error(404)
        return super().do_GET()

    def do_POST(self):
        host = self.headers.get('Host', '')
        hosted = os.environ.get('VERCEL') == '1'
        if not hosted and host not in ('localhost:8001','127.0.0.1:8001'):
            return self.send_error(403)
        origin = self.headers.get('Origin')
        if origin:
            from urllib.parse import urlsplit
            parsed = urlsplit(origin)
            if parsed.netloc != host or parsed.scheme not in ('http', 'https'):
                return self.send_error(403)
        try:
            n = int(self.headers.get('Content-Length',0))
            if not 0 < n <= 2_000_000: raise ValueError('Dữ liệu quá lớn hoặc rỗng.')
            if not self.headers.get('Content-Type','').startswith('application/json'): raise ValueError('Yêu cầu dữ liệu JSON.')
            data = json.loads(self.rfile.read(n))
            if self.path == '/api/export':
                blob = make_word(data)
                self.send_response(200)
                self.send_header('Content-Type','application/vnd.openxmlformats-officedocument.wordprocessingml.document')
                self.send_header('Content-Disposition','attachment; filename="van-ban.docx"')
                self.send_header('Content-Length',str(len(blob)))
                self.end_headers(); self.wfile.write(blob)
                return
            if self.path != '/api/ai': return self.send_error(404)
            key = data.get('key','').strip()
            model = data.get('model','').strip()
            endpoint = PROVIDERS.get(data.get('provider'))
            if not key or not model or not endpoint: raise ValueError('Hãy nhập API key, tên model và chọn nhà cung cấp.')
            mode = data.get('mode','generate')
            task = ('Soạn văn bản hoàn chỉnh dựa trên yêu cầu và mẫu. Chỉ trả nội dung văn bản.' if mode == 'generate' else 'Rà soát bản thảo: nêu rõ vị trí, vấn đề và đề xuất sửa. Phân biệt nhận xét về nội dung với thể thức; không khẳng định tuân thủ pháp luật khi chưa đủ căn cứ.')
            payload = {'model':model,'messages':[{'role':'system','content':'Bạn là trợ lý soạn văn bản hành chính bằng tiếng Việt. Không tự bịa căn cứ pháp lý, số hiệu, dữ kiện. Giữ chỗ trống cho thông tin thiếu. '+task},{'role':'user','content':data.get('prompt','')}]}
            req = urllib.request.Request(endpoint, data=json.dumps(payload).encode(), headers={'Authorization':'Bearer '+key,'Content-Type':'application/json'})
            try:
                with urllib.request.urlopen(req,timeout=120) as response: result = json.load(response)
            except urllib.error.HTTPError as exc:
                raise ValueError({401:'API key không hợp lệ.',403:'Tài khoản không có quyền truy cập model.',429:'Đã hết hạn mức hoặc gửi quá nhiều yêu cầu.'}.get(exc.code,'Nhà cung cấp AI trả lỗi HTTP '+str(exc.code)+'. Kiểm tra tên model và tài khoản.')) from None
            except (urllib.error.URLError,TimeoutError): raise ValueError('Không kết nối được AI. Kiểm tra Internet và thử lại.') from None
            text = result['choices'][0]['message']['content']
            if not isinstance(text,str) or not text.strip(): raise ValueError('AI không trả về nội dung văn bản.')
            self.reply(200,{'text':text})
        except (ValueError,KeyError,IndexError,TypeError) as exc:
            self.reply(400,{'error':str(exc) if isinstance(exc,ValueError) else 'Phản hồi không đúng định dạng.'})
        except Exception:
            self.reply(500,{'error':'Máy chủ gặp lỗi. Hãy thử lại.'})

    def reply(self,code,obj):
        blob = json.dumps(obj,ensure_ascii=False).encode()
        self.send_response(code); self.send_header('Content-Type','application/json; charset=utf-8')
        self.send_header('Cache-Control','no-store'); self.send_header('Content-Length',str(len(blob)))
        self.end_headers(); self.wfile.write(blob)

if __name__ == '__main__':
    print('Mo http://localhost:8001 - Ctrl+C de dung',flush=True)
    ThreadingHTTPServer(('127.0.0.1',8001),Handler).serve_forever()
