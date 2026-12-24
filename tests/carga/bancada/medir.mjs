// Mede, por rota, o que uma chamada custa: tempo, consultas ao banco, CPU de cada serviço e bytes na rede; depois a vazão
// das rotas que mais acontecem num dia de treinamento. Sem dependências: node medir.mjs <saida.json>
import https from 'node:https';
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { performance } from 'node:perf_hooks';

const [saida] = process.argv.slice(2);
const SENHA = process.env.SENHA;
const EMPRESA = 'microsoft-demo.bancada.test', OPERACAO = 'ops.bancada.test';
const SERVICOS = ['api', 'postgres', 'web'];

const docker = (...args) => execFileSync('docker', args, { encoding: 'utf8', maxBuffer: 1 << 26 });
const cgroup = Object.fromEntries(SERVICOS.map(nome => {
  const id = docker('compose', '--project-name', 'bancada', 'ps', '--no-trunc', '--quiet', nome).trim();
  return [nome, `/sys/fs/cgroup/system.slice/docker-${id}.scope`];
}));
const cpu = () => Object.fromEntries(SERVICOS.map(nome =>
  [nome, Number(/usage_usec (\d+)/.exec(readFileSync(`${cgroup[nome]}/cpu.stat`, 'utf8'))[1]) / 1000]));
const memoria = () => Object.fromEntries(SERVICOS.map(nome => [nome, Math.round(Number(readFileSync(`${cgroup[nome]}/memory.current`, 'utf8')) / 1048576)]));
const sql = texto => docker('compose', '--project-name', 'bancada', 'exec', '-T', 'postgres', 'psql', '-U', 'sipat_online', '-d', 'sipat_online', '-At', '-c', texto).trim();
const consultas = () => JSON.parse(sql(`SELECT coalesce(json_agg(q), '[]') FROM (
  SELECT calls, round(total_exec_time::numeric, 2)::float AS ms, rows, left(regexp_replace(query, '\\s+', ' ', 'g'), 400) AS texto
  FROM pg_stat_statements WHERE query NOT ILIKE '%pg_stat_statements%' ORDER BY total_exec_time DESC LIMIT 200) q`));

class Pessoa {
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

  async entrar(login) {
    this.token = (await this.json('GET', '/api/identity/antiforgery')).requestToken;
    const caminho = this.host === OPERACAO ? '/api/platform/identity/login' : '/api/identity/login';
    const resposta = await this.pedir('POST', caminho, { loginIdentifier: login, password: SENHA });
    if (resposta.status >= 400) throw new Error(`entrar ${login}: ${resposta.status} ${resposta.bytes.toString().slice(0, 300)}`);
    this.token = (await this.json('GET', '/api/identity/antiforgery')).requestToken;
    return resposta.ms;
  }
}

const ordem = lista => [...lista].sort((a, b) => a - b);
const quantil = (lista, q) => ordem(lista)[Math.min(lista.length - 1, Math.floor(lista.length * q))];
const arredondar = (valor, casas = 1) => Number(valor.toFixed(casas));

async function medirRota(quem, nome, caminho, { metodo = 'GET', corpo } = {}) {
  const pedir = extra => quem.pedir(metodo, caminho, typeof corpo === 'function' ? corpo() : corpo, extra);
  const primeira = await pedir();
  if (primeira.status >= 400) return { nome, caminho, erro: `${primeira.status} ${primeira.bytes.toString().slice(0, 200)}` };
  for (let i = 0; i < 4; i++) await pedir();
  const inteiro = metodo === 'GET' ? (await pedir({ 'accept-encoding': 'identity' })).bytes.length : primeira.bytes.length;
  const vezes = primeira.ms > 400 ? 8 : 40;
  sql('SELECT pg_stat_statements_reset()');
  const antes = cpu(), tempos = [];
  for (let i = 0; i < vezes; i++) tempos.push((await pedir()).ms);
  const depois = cpu(), feitas = consultas();
  return {
    nome, caminho, p50: arredondar(quantil(tempos, 0.5)), p95: arredondar(quantil(tempos, 0.95)), primeira: arredondar(primeira.ms),
    consultas: arredondar(feitas.reduce((soma, item) => soma + item.calls, 0) / vezes), banco: arredondar(feitas.reduce((soma, item) => soma + item.ms, 0) / vezes, 2),
    cpu: Object.fromEntries(SERVICOS.map(servico => [servico, arredondar((depois[servico] - antes[servico]) / vezes, 2)])),
    kb: arredondar(primeira.bytes.length / 1024), kbInteiro: arredondar(inteiro / 1024), codificacao: primeira.codificacao,
    piores: feitas.slice(0, 4).map(item => ({ vezes: arredondar(item.calls / vezes, 2), ms: arredondar(item.ms / vezes, 2), linhas: arredondar(item.rows / vezes, 0), texto: item.texto })),
  };
}

/** A mesma coisa pedida por muita gente ao mesmo tempo, por alguns segundos. */
async function medirVazao(nome, simultaneos, segundos, pedir) {
  const fim = performance.now() + segundos * 1000, tempos = [], falhas = {}, antes = cpu(), inicio = performance.now();
  await Promise.all(Array.from({ length: simultaneos }, async (_, i) => {
    for (let vez = 0; performance.now() < fim; vez++) {
      const resposta = await pedir(i, vez).catch(erro => ({ status: erro.code ?? 'erro', ms: 0 }));
      if (resposta === null) return;
      if (resposta.status < 400) tempos.push(resposta.ms); else falhas[resposta.status] = (falhas[resposta.status] ?? 0) + 1;
    }
  }));
  const duracao = (performance.now() - inicio) / 1000, depois = cpu();
  return {
    nome, simultaneos, porSegundo: arredondar(tempos.length / duracao), p50: arredondar(quantil(tempos, 0.5)), p95: arredondar(quantil(tempos, 0.95)),
    p99: arredondar(quantil(tempos, 0.99)), falhas,
    cpu: Object.fromEntries(SERVICOS.map(servico => [servico, arredondar((depois[servico] - antes[servico]) / Math.max(1, tempos.length), 2)])),
  };
}

const participante = new Pessoa(EMPRESA), admin = new Pessoa(EMPRESA), operador = new Pessoa(OPERACAO);
await participante.entrar('pessoa42');
await admin.entrar('admin');
await operador.entrar('operador');

const casa = await participante.json('GET', '/api/learning/home');
const dia = casa.experiences.find(item => item.lessons.some(aula => !aula.isBonus && !aula.isCompleted)) ?? casa.experiences[0];
const aula = dia.lessons.find(item => !item.isBonus && !item.isCompleted) ?? dia.lessons[0];
const diaId = dia.track.id, aulaId = aula.id;
const comJogos = casa.experiences.find(item => item.activities?.length)?.track.id ?? diaId;
const sessao = await participante.json('POST', `/api/learning/tracks/${diaId}/lessons/${aulaId}/playback`, {});
const sipats = await admin.json('GET', '/api/admin/sipats');
const sipatId = (sipats.items ?? sipats)[0].id;
const empresaId = '11111111-1111-1111-1111-111111111111';
let posicao = 0;

const rotas = [];
const medir = async (quem, nome, caminho, opcoes) => {
  const linha = await medirRota(quem, nome, caminho, opcoes).catch(erro => ({ nome, caminho, erro: String(erro).slice(0, 200) }));
  rotas.push(linha);
  console.log(linha.erro ? `!! ${nome}: ${linha.erro}` : `${nome}: ${linha.p50} ms, ${linha.consultas} consultas (${linha.banco} ms), api ${linha.cpu.api} + banco ${linha.cpu.postgres} ms de CPU, ${linha.kb} KB`);
};

await medir(participante, 'empresa', '/api/tenant/branding');
await medir(participante, 'sessão', '/api/identity/session');
await medir(participante, 'token', '/api/identity/antiforgery');
await medir(participante, 'início', '/api/learning/home');
await medir(participante, 'dias', '/api/learning/tracks');
await medir(participante, 'dia', `/api/learning/tracks/${diaId}`);
await medir(participante, 'jogos do dia', `/api/learning/tracks/${comJogos}/activities`);
await medir(participante, 'abrir vídeo', `/api/learning/tracks/${diaId}/lessons/${aulaId}/playback`, { metodo: 'POST', corpo: {} });
await medir(participante, 'salvar trecho', `/api/learning/tracks/${diaId}/lessons/${aulaId}/ranges`, { metodo: 'POST',
  corpo: () => ({ sessionId: sessao.sessionId, startMilliseconds: posicao, endMilliseconds: posicao += 20, positionMilliseconds: posicao }) });
await medir(participante, 'comentários do vídeo', `/api/learning/tracks/${diaId}/lessons/${aulaId}/comments`);
await medir(participante, 'curtida do vídeo', `/api/learning/tracks/${diaId}/lessons/${aulaId}/like`);
await medir(participante, 'minhas curtidas', '/api/learning/video-reactions');
await medir(participante, 'ranking', '/api/learning/ranking');
await medir(participante, 'sorteios', '/api/learning/draws');
await medir(participante, 'meus certificados', '/api/learning/certificates');
await medir(participante, 'chat: estado', '/api/chat/state');
await medir(participante, 'chat: mensagens', '/api/chat/messages?group=company');
await medir(participante, 'ajuda', '/api/help');
await medir(participante, 'perfil', '/api/profile');

for (const [nome, caminho] of [
  ['adm: o que pode', '/api/admin/capabilities'], ['adm: treinamentos', '/api/admin/sipats'], ['adm: participação', '/api/admin/learning/participation'],
  ['adm: pessoas', '/api/admin/users/participants?offset=0&limit=100'], ['adm: perfis', '/api/admin/users/participants/profiles'], ['adm: unidades e setores', '/api/admin/registry'],
  ['adm: equipe', '/api/admin/team'], ['adm: ranking', '/api/admin/learning/ranking'], ['adm: jogos', '/api/admin/learning/ranking/games'],
  ['adm: comentários', '/api/admin/comments'], ['adm: comentários a ver', '/api/admin/comments/attention'], ['adm: curtidas', '/api/admin/video-likes'],
  ['adm: certificados', '/api/admin/learning/certificates/people'], ['adm: lista de certificados', '/api/admin/learning/certificates'], ['adm: catálogo', '/api/admin/sipat-catalog'],
  ['adm: jogos do editor', '/api/admin/training-editor/modules'], ['adm: editor', `/api/admin/training-editor/sipats/${sipatId}`], ['adm: público', `/api/admin/sipats/${sipatId}/audience`],
  ['adm: plano da semana', `/api/admin/sipats/${sipatId}/plan`], ['adm: sorteios', '/api/admin/draws'], ['adm: ajuda', '/api/admin/help/requests'],
  ['adm: chat', '/api/admin/chat/state'], ['adm: vídeos', '/api/admin/company-videos'],
]) await medir(admin, nome, caminho);

for (const [nome, caminho] of [
  ['ops: painel', '/api/platform/dashboard'], ['ops: empresas', '/api/platform/companies'], ['ops: usuários', '/api/platform/users'], ['ops: unidades', '/api/platform/units'],
  ['ops: empresa', `/api/platform/companies/${empresaId}`], ['ops: pessoas da empresa', `/api/platform/companies/${empresaId}/employees`], ['ops: vídeos', '/api/platform/catalog/videos'],
  ['ops: treinamentos', '/api/platform/catalog/courses'], ['ops: jogos', '/api/platform/catalog/modules'], ['ops: números dos jogos', '/api/platform/catalog/modules/metrics'],
  ['ops: curtidas', '/api/platform/video-likes'], ['ops: comentários', '/api/platform/comments'], ['ops: chat', '/api/platform/chat/companies'],
  ['ops: qualidade', '/api/platform/playback-quality'], ['ops: entradas', '/api/platform/entries'], ['ops: financeiro', '/api/platform/finance'],
]) await medir(operador, nome, caminho);

// um dia de treinamento: 64 pessoas pedindo sem parar
const turma = Array.from({ length: 64 }, () => new Pessoa(EMPRESA));
await Promise.all(turma.map((pessoa, i) => pessoa.entrar(`pessoa${100 + i}`)));
const vazao = [];
const correr = async (...args) => { vazao.push(await medirVazao(...args)); console.log(JSON.stringify(vazao.at(-1))); };
await correr('início', 64, 6, i => turma[i].pedir('GET', '/api/learning/home'));
await correr('dia', 64, 6, i => turma[i].pedir('GET', `/api/learning/tracks/${diaId}`));
const sessoes = await Promise.all(turma.map(pessoa => pessoa.json('POST', `/api/learning/tracks/${diaId}/lessons/${aulaId}/playback`, {})));
await correr('salvar trecho', 64, 6, (i, vez) => turma[i].pedir('POST', `/api/learning/tracks/${diaId}/lessons/${aulaId}/ranges`,
  { sessionId: sessoes[i].sessionId, startMilliseconds: vez * 20, endMilliseconds: vez * 20 + 20, positionMilliseconds: vez * 20 + 20 }));
await correr('chat: estado', 64, 4, i => turma[i].pedir('GET', '/api/chat/state'));
await correr('página (HTML)', 64, 4, i => turma[i].pedir('GET', '/learning'));

// o começo do turno: 600 logins de uma vez, e quanto espera quem já estava dentro
const login = [], espera = [];
let chegando = true;
const deDentro = (async () => { while (chegando) { espera.push((await turma[0].pedir('GET', '/api/identity/session')).ms); await new Promise(r => setTimeout(r, 20)); } })();
const antesDoTurno = cpu(), inicioDoTurno = performance.now();
let proxima = 1000;
await Promise.all(Array.from({ length: 100 }, async () => { while (proxima < 1600) login.push(await new Pessoa(EMPRESA).entrar(`pessoa${proxima++}`)); }));
const duracaoDoTurno = (performance.now() - inicioDoTurno) / 1000, depoisDoTurno = cpu();
chegando = false;
await deDentro;
const turno = {
  porSegundo: arredondar(login.length / duracaoDoTurno), p50: arredondar(quantil(login, 0.5)), p95: arredondar(quantil(login, 0.95)),
  cpuApi: arredondar((depoisDoTurno.api - antesDoTurno.api) / login.length, 2), dentroP50: arredondar(quantil(espera, 0.5)), dentroP95: arredondar(quantil(espera, 0.95)),
};
console.log('turno', JSON.stringify(turno));
writeFileSync(saida, JSON.stringify({ rotas, vazao, turno, memoria: memoria() }, null, 1));
process.exit(0);
