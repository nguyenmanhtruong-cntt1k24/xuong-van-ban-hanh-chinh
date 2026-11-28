import { isIP } from 'node:net';

// Transport only: all authentication, business logic and SQL run in ASP.NET Core.
// Based on the handler contract in vercel/examples/solutions/node-hello-world.
const origins = new Set([
  'https://xuong-van-ban-hanh-chinh.vercel.app',
  'https://xuong-van-ban-hanh-chinh-nguyenmanhtruong-cntt1k24s-projects.vercel.app',
]);
const routes = new Set(['/api/health', '/api/auth', '/api/data', '/api/admin', '/api/export', '/api/ai']);
const limit = 2_000_000;
export const config = { api: { bodyParser: false } };

export default async function handler(req, res) {
  res.setHeader('Cache-Control', 'no-store');
  res.setHeader('X-Content-Type-Options', 'nosniff');
  const fail = (status, error) => {
    res.statusCode = status;
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    res.end(JSON.stringify({ error }));
  };
  const requestUrl = new URL(req.url, 'https://local.invalid');
  if (!routes.has(requestUrl.pathname)) return fail(404, 'Không tìm thấy API.');
  if (!['GET', 'POST'].includes(req.method)) return fail(405, 'Phương thức không được hỗ trợ.');
  const suppliedOrigin = req.headers.origin;
  const host = req.headers.host;
  const ownOrigin = typeof host === 'string' ? `https://${host}` : '';
  if (!origins.has(ownOrigin)) return fail(403, 'Địa chỉ website không được phép.');
  if (suppliedOrigin && (typeof suppliedOrigin !== 'string' || suppliedOrigin !== ownOrigin)) {
    return fail(403, 'Không được phép gửi yêu cầu từ nguồn này.');
  }
  if (req.method === 'POST' && !suppliedOrigin) return fail(403, 'Thiếu nguồn yêu cầu.');
  if (process.env.LOCAL_DOTNET_MAINTENANCE === 'true') {
    res.setHeader('Retry-After', '60');
    return fail(503, 'Đang chuyển dữ liệu sang máy chủ mới. Vui lòng thử lại sau ít phút.');
  }
  let upstream;
  try {
    upstream = new URL(process.env.LOCAL_DOTNET_URL);
    if (upstream.protocol !== 'https:' || !/^[a-z0-9-]+\.trycloudflare\.com$/.test(upstream.hostname)
      || upstream.port || upstream.username || upstream.password || upstream.pathname !== '/' || upstream.search || upstream.hash) throw new Error();
  } catch { return fail(503, 'Chưa cấu hình máy chủ C#.'); }
  const token = process.env.LOCAL_DOTNET_TOKEN;
  if (!token || !/^[a-f0-9]{64}$/i.test(token)) return fail(503, 'Chưa cấu hình kết nối máy chủ.');
  const headers = { 'Origin': ownOrigin, 'X-Local-Backend-Token': token, 'Accept': '*/*' };
  for (const name of ['cookie', 'x-account-id', 'content-type']) {
    if (typeof req.headers[name] === 'string') headers[name] = req.headers[name];
  }
  // Vercel overwrites x-real-ip; never forward caller-supplied proxy/guard headers.
  const ip = req.headers['x-real-ip'];
  if (typeof ip === 'string' && isIP(ip)) headers['X-VanBan-Client-IP'] = ip;
  let body;
  if (req.method === 'POST') {
    if (!/^application\/json(?:\s*;|$)/i.test(String(req.headers['content-type'] || ''))) return fail(400, 'Yêu cầu dữ liệu JSON.');
    if (Number(req.headers['content-length']) > limit) return fail(413, 'Dữ liệu quá lớn.');
    try {
      const parts = []; let size = 0;
      for await (const chunk of req) {
        const bytes = Buffer.isBuffer(chunk) ? chunk : Buffer.from(chunk);
        size += bytes.length;
        if (size > limit) return fail(413, 'Dữ liệu quá lớn.');
        parts.push(bytes);
      }
      body = Buffer.concat(parts);
    } catch { return fail(400, 'Không đọc được dữ liệu.'); }
  }
  upstream.pathname = requestUrl.pathname;
  upstream.search = requestUrl.search;
  try {
    const response = await fetch(upstream, { method: req.method, headers, body, redirect: 'manual', signal: AbortSignal.timeout(145_000) });
    if (response.status >= 300 && response.status < 400) return fail(502, 'Máy chủ trả về chuyển hướng không hợp lệ.');
    res.statusCode = response.status;
    for (const name of ['content-type', 'content-disposition', 'retry-after']) {
      if (response.headers.has(name)) res.setHeader(name, response.headers.get(name));
    }
    const cookies = response.headers.getSetCookie();
    if (cookies.length) res.setHeader('Set-Cookie', cookies);
    res.end(Buffer.from(await response.arrayBuffer()));
  } catch { return fail(503, 'Không kết nối được máy chủ tại máy tính. Kiểm tra C# và đường hầm đang chạy.'); }
}
