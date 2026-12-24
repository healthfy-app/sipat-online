import fs from 'node:fs';
export const env = process.env;
export const base = env.BASE;
export const at = key => (key ? `https://${key}.${base}` : `https://${base}`);
export const sleep = ms => new Promise(done => setTimeout(done, ms));
export const save = (name, value) => fs.writeFileSync(name, JSON.stringify(value, null, 1));
export const load = name => JSON.parse(fs.readFileSync(name, 'utf8'));

/** Uma pessoa com o seu login: guarda os cookies e o token antifalsificação, como o navegador. */
export class Person {
  constructor(name, origin, { jar = {}, headers = {} } = {}) { Object.assign(this, { name, origin, jar, headers, token: null }); }
  async raw(method, path, body, extra = {}) {
    const headers = { accept: 'application/json', origin: this.origin, ...this.headers, ...extra };
    const cookies = Object.entries(this.jar).map(([key, value]) => `${key}=${value}`).join('; ');
    if (cookies) headers.cookie = cookies;
    if (method !== 'GET') headers['X-CSRF-TOKEN'] = this.token ?? '';
    const form = body instanceof FormData;
    if (body !== undefined && !form) headers['content-type'] = 'application/json';
    const response = await fetch(this.origin + path, { method, headers, redirect: 'manual', signal: AbortSignal.timeout(60000),
      body: body === undefined ? undefined : form ? body : JSON.stringify(body) });
    for (const line of response.headers.getSetCookie()) {
      const pair = line.split(';')[0]; const cut = pair.indexOf('='); const value = pair.slice(cut + 1);
      if (value) this.jar[pair.slice(0, cut)] = value; else delete this.jar[pair.slice(0, cut)];
    }
    const bytes = Buffer.from(await response.arrayBuffer()); const type = response.headers.get('content-type') ?? '';
    let json; if (type.includes('json')) try { json = JSON.parse(bytes.toString('utf8')); } catch { /* fica sem */ }
    return { status: response.status, type, bytes, json, text: type.includes('json') || type.startsWith('text') ? bytes.toString('utf8') : '' };
  }
  async refresh() { this.token = (await this.raw('GET', '/api/identity/antiforgery')).json?.requestToken ?? null; }
  async call(method, path, body, extra) {
    if (method !== 'GET' && !this.token) await this.refresh();
    let answer = await this.raw(method, path, body, extra);
    if (method !== 'GET' && answer.status === 400 && /antifalsifica/i.test(answer.text)) { await this.refresh(); answer = await this.raw(method, path, body, extra); }
    return answer;
  }
  get = path => this.call('GET', path);
  post = (path, body = {}) => this.call('POST', path, body);
  put = (path, body) => this.call('PUT', path, body);
  async login(who, password, platform = false) {
    const answer = await this.post(platform ? '/api/platform/identity/login' : '/api/identity/login', { loginIdentifier: who, password });
    await this.refresh();
    return answer;
  }
  kept() { return { name: this.name, origin: this.origin, jar: this.jar, headers: this.headers }; }
}
export const back = kept => new Person(kept.name, kept.origin, { jar: { ...kept.jar }, headers: kept.headers });
