/** Shared HTTP transport. Domain modules own routes and request payloads. */
let account: number | undefined;

export function setAccount(id?: number): void {
  account = id;
}

export async function request(path: string, body?: unknown, signal?: AbortSignal): Promise<Response> {
  const response = await fetch(path, {
    method: body === undefined ? 'GET' : 'POST',
    credentials: 'same-origin',
    cache: 'no-store',
    signal: signal ?? AbortSignal.timeout(90000),
    headers: {
      ...(body === undefined ? {} : {'Content-Type': 'application/json'}),
      ...(account ? {'X-Account-ID': String(account)} : {}),
    },
    ...(body === undefined ? {} : {body: JSON.stringify(body)}),
  });
  if (!response.ok) {
    const data = await response.json().catch(() => ({}));
    if (account && [401, 409].includes(response.status) && path !== '/api/admin') {
      window.dispatchEvent(new Event('session-expired'));
    }
    throw Error(data.error || `Yêu cầu thất bại (${response.status}).`);
  }
  return response;
}

export async function api<T>(path: string, body?: unknown): Promise<T> {
  return (await request(path, body)).json();
}
