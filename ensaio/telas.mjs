// telas.mjs <rótulo>: abre as telas de cada nível num Chrome sem janela, no computador e no celular; guarda foto, texto e erros
import fs from 'node:fs';
import { at, back, env, load, save, sleep } from './lib.mjs';
import { openChrome, openTab } from './chrome.mjs';
const label = process.argv[2]; const state = load('/tmp/estado.json'); const { ids, demo } = state; const out = `/tmp/saida/telas-${label}`; fs.mkdirSync(out, { recursive: true });
const [op, admin, bia, , demoAdmin, maria, gina] = state.people.map(back); const nobody = origin => ({ origin, jar: {} });
const c = `/platform/companies/${ids.companyId}`;
const screens = [
  ['login-operacao', nobody(at('ops')), '/login'], ['login-empresa', nobody(at('ensaio1')), '/login'], ['login-exemplo', nobody(at('microsoft-demo')), '/login'], ['cadastro', nobody(at('ensaio1')), '/cadastro'], ['esqueci-senha', nobody(at('ensaio1')), '/esqueci-senha'], ['site', nobody(at('')), '/'],
  ...['dashboard', 'companies', 'courses', 'videos', 'pendentes', 'orcamentos', 'financeiro', 'parceiros', 'mapa', 'settings', 'chat', 'curtidas', 'qualidade'].map(name => [`operacao-${name}`, op, `/platform/${name}`]),
  ['operacao-treinamento', op, `/platform/courses/${ids.courseId}`], ['operacao-treinamento-editar', op, `/platform/courses/${ids.courseId}/edit`],
  ['operacao-empresa', op, c], ...['funcionalidades', 'ranking', 'treinamentos', 'sorteio', 'comentarios', 'ciclo-de-vida', 'autocadastro'].map(name => [`operacao-empresa-${name}`, op, `${c}/${name}`]), ['operacao-empresa-exemplo', op, `/platform/companies/${demo}`],
  ...['dashboard', 'treinamentos', 'administracao', 'appearance', 'autocadastro', 'cadastro', 'certificados', 'certificate', 'chat', 'comentarios', 'curtidas', 'learning', 'plano', 'ranking', 'sorteio', 'videos'].map(name => [`admin-${name}`, admin, `/admin/${name}`]),
  ['admin-treinamento', admin, `/admin/treinamentos/${ids.sipatId}`], ['admin-treinamento-editar', admin, `/admin/treinamentos/${ids.sipatId}/editar`],
  ['exemplo-dashboard', demoAdmin, '/admin/dashboard'], ['exemplo-treinamentos', demoAdmin, '/admin/treinamentos'], ['exemplo-ranking', demoAdmin, '/admin/ranking'],
  ['aluno', bia, '/learning'], ['aluno-dia', bia, `/learning/tracks/${ids.trackId}`], ['aluno-treinamento', bia, `/learning/treinamentos/${ids.sipatId}`], ['aluno-certificados', bia, '/learning/certificates'], ['aluno-ranking', bia, '/learning/ranking'], ['aluno-sorteio', bia, `/learning/sorteio/${ids.drawId}`], ['aluno-chat', bia, '/learning/chat'], ['aluno-perfil', bia, '/perfil'], ['aluno-avatar', bia, '/learning/avatar'], ['novidades', bia, '/novidades'],
  ['aluno-exemplo', maria, '/learning'], ['privacidade', nobody(at('ensaio1')), '/privacidade'], ['privacidade-aluno', bia, '/privacidade'],
  ['login-parceira', nobody(at('parceira1')), '/login'], ...['', '/conteudos', '/colaboradores', '/curtidas', '/chat', '/identidade'].map(name => [`parceira${name.replace('/', '-')}`, gina, `/parceiro${name}`]), ['operacao-ver-parceira', op, `/platform/parceiros/${ids.partnerId}/ver`],
];
const phoneToo = /^(login|cadastro|site|aluno|parceira|admin-dashboard|admin-treinamentos|operacao-dashboard)/;
const jobs = screens.flatMap(([name, person, path]) => [{ name, person, path, size: { width: 1366, height: 768 } }, ...(phoneToo.test(name) ? [{ name: `${name}-celular`, person, path, size: { width: 390, height: 844, phone: true } }] : [])]);
const browser = await openChrome(); const found = {};
try {
  await Promise.all(Array.from({ length: 4 }, async () => {
    for (let job = jobs.shift(); job; job = jobs.shift()) {
      const tab = await openTab(browser, job.person, job.size);
      try { await tab.go(job.person.origin + job.path); await tab.shot(`${out}/${job.name}.png`); found[job.name] = { end: await tab.run('location.pathname'), text: await tab.run('document.body.innerText'), errors: tab.take() }; }
      catch (error) { found[job.name] = { end: '?', text: '', errors: [`ensaio: ${error.message}`] }; }
      await tab.close();
    }
  }));
  // o login de verdade, pela tela: digita e entra; depois, um vídeo tocando
  for (const [name, origin, who, password] of [['entra-operacao', at('ops'), env.PLATFORM_OPERATOR_LOGIN_IDENTIFIER, env.PLATFORM_OPERATOR_PASSWORD], ['entra-aluno', at('ensaio1'), 'caio', env.PESSOAS_SENHA]]) {
    const tab = await openTab(browser, { origin, jar: {} }, { width: 1366, height: 768 });
    try {
      await tab.go(`${origin}/login`);
      for (const [index, text] of [[0, who], [1, password]]) { await tab.run(`document.querySelectorAll('form input')[${index}].focus()`); await tab.send('Input.insertText', { text }); }
      for (const type of ['keyDown', 'keyUp']) await tab.send('Input.dispatchKeyEvent', { type, key: 'Enter', code: 'Enter', windowsVirtualKeyCode: 13, text: type === 'keyDown' ? '\r' : undefined });
      await sleep(1500); await tab.calm(); await tab.shot(`${out}/${name}.png`); found[name] = { end: await tab.run('location.pathname'), text: await tab.run('document.body.innerText'), errors: tab.take() };
      if (name === 'entra-aluno') {
        await tab.go(`${origin}/learning/tracks/${ids.trackId}`);
        const began = await tab.run(`(async () => { const wait = ms => new Promise(r => setTimeout(r, ms)); const find = () => document.querySelector('video'); for (let i = 0; i < 20 && !find(); i++) { [...document.querySelectorAll('button')].find(b => /assistir|começar|continuar|tocar|reproduzir/i.test(b.innerText + ' ' + (b.getAttribute('aria-label') ?? '')))?.click(); await wait(300); } const v = find(); if (!v) return 'sem vídeo na tela'; v.muted = true; try { await v.play(); } catch (e) { return 'não tocou: ' + e.message; } await wait(7000); return JSON.stringify({ andou: +v.currentTime.toFixed(1), duracao: v.duration, erro: v.error?.message ?? null, de: v.currentSrc.replace(/\\?.*/, '').replace(/[0-9a-f-]{20,}/g, '…') }); })()`);
        await tab.shot(`${out}/video.png`); console.log(`vídeo no portal: ${began}`); found.video = { end: '', text: '', errors: tab.take() };
      }
    } catch (error) { found[name] = { end: '?', text: '', errors: [`ensaio: ${error.message}`] }; }
    await tab.close();
  }
} finally { browser.close(); }
save(`/tmp/saida/telas-${label}.json`, found);
console.log(`${label}: ${Object.keys(found).length} telas; entraram pela tela: ${found['entra-operacao']?.end} e ${found['entra-aluno']?.end}`);
const errors = new Map(); for (const [name, { errors: list }] of Object.entries(found)) for (const error of list) errors.set(error, [...(errors.get(error) ?? []), name]);
for (const [error, names] of errors) console.log(`  ${error.slice(0, 260)}  [${names.length > 3 ? `${names.length} telas, como ${names[0]}` : names.join(', ')}]`);
process.exit(0);
