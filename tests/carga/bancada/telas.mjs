// Abre as telas e mede o que a pessoa sente: quando a tela aparece, quanto tempo ela fica travada e quanto se baixa; depois,
// o que ela toca lá dentro. Sem dependências: node telas.mjs <arquivo.json>, que é criado ou ganha as telas.
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { Aba, CELULAR, ESCRITORIO, esperar, esquecer, fechar, navegadorDe, solto } from './navegador.mjs';
import { arredondar, EMPRESA, OPERACAO, Pessoa, quantil } from './pessoa.mjs';

const [arquivo] = process.argv.slice(2);
const SENHA = process.env.SENHA, VEZES = Number(process.env.VEZES ?? 5);

/** Abre a tela numa aba nova e espera ela sossegar. */
async function abrir(contexto, aparelho, url, pronto) {
  const aba = await Aba.abrir(contexto, aparelho);
  await aba.na('Page.navigate', { url });
  const levou = await aba.ate(pronto);
  await aba.sossegar();
  const medidas = await aba.medidas();
  const { metrics } = await aba.na('Performance.enable').then(() => aba.na('Performance.getMetrics'));
  await aba.fechar();
  return { 'aparece (FCP) ms': medidas.fcp, 'conteúdo (LCP) ms': medidas.lcp, 'pronta ms': levou ?? 25_000, 'travada ms': medidas.travado, 'maior trava ms': medidas.maior,
    'pulo ×1000': medidas.pulo * 1000, 'nós na página': metrics.find(item => item.name === 'Nodes').value, pedidos: aba.pedidos, 'KB na rede': aba.bytes / 1024, 'KB de JavaScript': aba.js / 1024,
    lista: aba.lista, oque: medidas.oque, pulos: medidas.pulos };
}

const participante = new Pessoa(EMPRESA), admin = new Pessoa(EMPRESA), operador = new Pessoa(OPERACAO);
await participante.entrar('pessoa50', SENHA);
await admin.entrar('admin', SENHA);
await operador.entrar('operador', SENHA);
const casa = await participante.json('GET', '/api/learning/home');
const dia = casa.experiences.find(item => item.lessons.some(aula => !aula.isBonus && !aula.isCompleted)) ?? casa.experiences[0];

const LISTA = 'ul[aria-label="Seus treinamentos"] h2 a', TOCANDO = '(document.querySelector("video")?.currentSrc)';
const resumir = (nome, vezes, resto = {}) => ({ nome, medidas: Object.fromEntries(Object.keys(vezes[0]).filter(chave => typeof vezes[0][chave] === 'number')
  .map(chave => [chave, arredondar(quantil(vezes.map(vez => vez[chave]), 0.5), 0)])), ...resto });

const medidas = [];
// de volta: o que não muda já está guardado no navegador
for (const [nome, pessoa, aparelho, caminho, pronto, volta] of [
  ['login, primeira visita', null, CELULAR, '/login', 'input[type=password]', false],
  ['login, de volta', null, CELULAR, '/login', 'input[type=password]', true],
  ['início do participante, primeira visita', participante, CELULAR, '/learning', LISTA, false],
  ['início do participante, de volta', participante, CELULAR, '/learning', LISTA, true],
  ['dia com vídeo, de volta', participante, CELULAR, `/learning/tracks/${dia.track.id}`, TOCANDO, true],
  ['adm: visão geral, primeira visita', admin, ESCRITORIO, '/admin/dashboard', 'main table tbody tr', false],
  ['adm: visão geral, de volta', admin, ESCRITORIO, '/admin/dashboard', 'main table tbody tr', true],
  ['adm: conteúdos, de volta', admin, ESCRITORIO, '/admin/treinamentos', 'main article, main table tbody tr, main li a', true],
  ['adm: colaboradores, de volta', admin, ESCRITORIO, '/admin/learning', 'main table tbody tr', true],
  ['ops: painel, de volta', operador, ESCRITORIO, '/platform', 'main h1, main h2', true],
  ['ops: biblioteca de vídeos, de volta', operador, ESCRITORIO, '/platform/videos', 'main img, main article, main li', true],
]) {
  const url = `https://${pessoa?.host ?? EMPRESA}${caminho}`, vezes = [];
  for (let i = 0; i < VEZES; i++) {
    const contexto = await navegadorDe(pessoa);
    try {
      if (volta) await abrir(contexto, solto(aparelho), url, pronto);
      vezes.push(await abrir(contexto, aparelho, url, pronto));
    } catch (erro) { console.log(`!! ${nome}: ${erro.message}`); }
    await esquecer(contexto);
  }
  if (!vezes.length) continue;
  medidas.push(resumir(nome, vezes, { lista: vezes[0].lista, oque: vezes[0].oque, pulos: vezes[0].pulos }));
  console.log(`\n== ${nome}\n${JSON.stringify(medidas.at(-1).medidas)}\nmaior conteúdo: ${vezes[0].oque}\npulos: ${vezes[0].pulos.join('\n       ') || 'nenhum'}\n   ${vezes[0].lista.slice(0, 90).join('\n   ')}`);
}

// uma visita inteira, toque por toque, na mesma aba; quem entra (com o login) começa sem sessão e escreve a senha
const toques = [];
const ENTRAR = 'form button[type=submit]';
for (const [quem, pessoa, aparelho, caminho, passos, login] of [
  ['participante que chega', new Pessoa(EMPRESA), CELULAR, '/login', [['entrar', ENTRAR, LISTA]], 'pessoa50'],
  ['administrador que chega', new Pessoa(EMPRESA), ESCRITORIO, '/login', [['entrar', ENTRAR, 'main table tbody tr']], 'admin'],
  ['participante', participante, CELULAR, '/learning', [
    ['abrir um treinamento', LISTA, '#training-title'],
    ['voltar ao início', 'a[aria-label$="início"]', LISTA],
    ['assistir agora', 'a[aria-label^="Assistir agora"]', TOCANDO],
    ['abrir o chat', 'button[aria-label^="Abrir o chat"]', 'section[aria-label="Chat da empresa"]'],
  ]],
  ['administrador', admin, ESCRITORIO, '/admin/dashboard', [
    ['conteúdos', 'aside a[href="/admin/treinamentos"]', '(location.pathname === "/admin/treinamentos" && document.querySelector("main article, main table tbody tr, main li a"))'],
    ['colaboradores', 'aside a[href="/admin/learning"]', '(location.pathname === "/admin/learning" && document.querySelector("main table tbody tr"))'],
    ['visão geral', 'aside a[href="/admin/dashboard"]', '(location.pathname === "/admin/dashboard" && document.querySelector("main table tbody tr"))'],
  ]],
]) {
  const vezes = new Map(passos.map(([nome]) => [nome, []]));
  for (let i = 0; i < VEZES; i++) {
    const contexto = await navegadorDe(login ? null : pessoa), aba = await Aba.abrir(contexto, aparelho);
    try {
      await aba.na('Page.navigate', { url: `https://${pessoa.host}${caminho}` });
      await aba.ate(passos[0][1]);
      await aba.sossegar();
      if (login) {
        await aba.escrever('form input:not([type=password])', login);
        await aba.escrever('form input[type=password]', SENHA);
        await esperar(3000);
      }
      for (const [nome, onde, pronto] of passos) vezes.get(nome).push(await aba.tocar(onde, pronto));
    } catch (erro) { console.log(`!! ${quem}: ${erro.message}`); }
    await esquecer(contexto);
  }
  for (const [nome, feitos] of vezes) if (feitos.length) { toques.push(resumir(`${quem}: ${nome}`, feitos)); console.log('toque', JSON.stringify(toques.at(-1))); }
}
writeFileSync(arquivo, JSON.stringify({ ...(existsSync(arquivo) ? JSON.parse(readFileSync(arquivo, 'utf8')) : {}), telas: medidas, toques }, null, 1));
fechar();
process.exit(0);
