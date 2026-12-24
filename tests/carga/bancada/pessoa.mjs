// Alguém com um navegador aberto na bancada: guarda os cookies, o token e a conexão.
import https from 'node:https';
import { performance } from 'node:perf_hooks';

export const EMPRESA = 'microsoft-demo.bancada.test', OPERACAO = 'ops.bancada.test';

export class Pessoa {
  constructor(host, conexoes = 1) {
    this.host = host;
    this.cookies = new Map();
    this.agent = new https.Agent({ keepAlive: true, maxSockets: conexoes, rejectUnauthorized: false, servername: host });
  }

  pedir(metodo, caminho, corpo, extra = {}) {
    const dados = corpo === undefined ? undefined : Buffer.from(JSON.stringify(corpo));
    const inicio = performance.now();
    return new Promise((resolver, recusar) => {
      const pedido = https.request({
        host: '127.0.0.1', port: 443, method: metodo, path: caminho, agent: this.agent, servername: this.host, rejectUnauthorized: false,
        headers: {
          host: this.host, accept: 'application/json', 'accept-encoding': 'gzip, deflate, br, zstd',
          ...(this.cookies.size ? { cookie: [...this.cookies].map(par => par.join('=')).join('; ') } : {}),
          ...(this.token ? { 'x-csrf-token': this.token } : {}),
          ...(dados ? { 'content-type': 'application/json', 'content-length': dados.length } : {}), ...extra,
        },
      }, resposta => {
        const partes = [];
        resposta.on('data', parte => partes.push(parte));
        resposta.on('end', () => {
          for (const linha of resposta.headers['set-cookie'] ?? []) {
            const [, nome, valor] = /^([^=]+)=([^;]*)/.exec(linha);
            this.cookies.set(nome, valor);
          }
          resolver({ status: resposta.statusCode, ms: performance.now() - inicio, bytes: Buffer.concat(partes), codificacao: resposta.headers['content-encoding'] ?? '' });
        });
      });
      pedido.on('error', recusar);
      pedido.end(dados);
    });
  }

  async json(metodo, caminho, corpo) {
    const resposta = await this.pedir(metodo, caminho, corpo, { 'accept-encoding': 'identity' });
    if (resposta.status >= 400) throw new Error(`${metodo} ${caminho}: ${resposta.status} ${resposta.bytes.toString().slice(0, 300)}`);
    return resposta.bytes.length ? JSON.parse(resposta.bytes.toString()) : null;
  }

  /** Entra e devolve quanto o login levou, em ms. */
  async entrar(login, senha) {
    this.token = (await this.json('GET', '/api/identity/antiforgery')).requestToken;
    const caminho = this.host === OPERACAO ? '/api/platform/identity/login' : '/api/identity/login';
    const resposta = await this.pedir('POST', caminho, { loginIdentifier: login, password: senha });
    if (resposta.status >= 400) throw new Error(`entrar ${login}: ${resposta.status} ${resposta.bytes.toString().slice(0, 300)}`);
    this.token = (await this.json('GET', '/api/identity/antiforgery')).requestToken;
    return resposta.ms;
  }
}

const ordem = lista => [...lista].sort((a, b) => a - b);
export const quantil = (lista, q) => ordem(lista)[Math.min(lista.length - 1, Math.floor(lista.length * q))];
export const arredondar = (valor, casas = 1) => Number(valor.toFixed(casas));
