// uso.mjs <empresa>: cria uma empresa e usa a plataforma como cada nível usa; cada passo diz o que o servidor respondeu
import fs from 'node:fs';
import { Person, at, env, save, sleep } from './lib.mjs';
const key = process.argv[2]; const password = env.PESSOAS_SENHA; let bad = 0; let count = 0;
const step = async (name, run) => {
  count++;
  // o vídeo dos dados de exemplo não tem arquivo aqui: só ele pode ser recusado
  const expected = /^maria: (abre|assistiu)/.test(name);
  try {
    const answer = await run(); const refused = answer?.status >= 400;
    if (refused && !expected) bad++;
    console.log(`${refused ? '✗' : '·'} ${name}: ${answer?.status ?? 'feito'}${refused ? ` ${answer.text.slice(0, 260)}` : ''}`);
    return answer?.json ?? answer;
  } catch (error) { bad++; console.log(`✗ ${name}: ${error.message}`); return null; }
};
const day = offset => new Date(Date.now() - 3 * 3600e3 + offset * 864e5).toISOString().slice(0, 10);
const file = (name, type) => new File([fs.readFileSync(`/tmp/midia/${name}`)], name, { type });
const form = parts => { const data = new FormData(); for (const [name, value] of Object.entries(parts)) data.append(name, value); return data; };
const ids = {};

const op = new Person('operacao', at('ops'));
await step('login da operação', () => op.login(env.PLATFORM_OPERATOR_LOGIN_IDENTIFIER, env.PLATFORM_OPERATOR_PASSWORD, true));
const company = await step('cria a empresa', () => op.post('/api/platform/companies', { key, name: `Empresa ${key}`, adminLoginIdentifier: `admin.${key}`, adminDisplayName: 'Ana Admin',
  adminPassword: password, plan: 'Diamante', maxPeople: 50, accessUntil: day(60) }));
const list = (await op.get('/api/platform/companies')).json; const companies = Array.isArray(list) ? list : list?.companies ?? list?.items ?? [];
ids.tenantId = ids.companyId = company?.id ?? company?.tenantId ?? companies.find(item => item.key === key)?.id;
await step('liga o chat', () => op.put(`/api/platform/chat/companies/${ids.companyId}`, { enabled: true }));
await step('liga o sorteio', () => op.put(`/api/platform/companies/${ids.companyId}/draw`, { enabled: true }));
const subject = await step('assunto', () => op.post('/api/platform/catalog/subjects', { name: `Assunto ${key}` }));
const category = await step('categoria', () => op.post('/api/platform/catalog/categories', { name: `Categoria ${key}` }));
const bytes = fs.readFileSync('/tmp/midia/video.mp4');
const sendVideo = async which => {
const upload = await step('começa o envio do vídeo', () => op.post('/api/platform/catalog/videos/uploads', { title: `Vídeo ${which} ${key}`, contentType: 'video/mp4', sizeBytes: bytes.length, durationMilliseconds: 20000 }));
if (upload?.uploadUrl) await step('envia o arquivo direto ao armazenamento', async () => { const sent = await fetch(upload.uploadUrl, { method: 'PUT', headers: upload.headers ?? {}, body: bytes }); return { status: sent.status, text: await sent.text() }; });
await step('termina o envio', () => op.post(`/api/platform/catalog/videos/uploads/${upload?.videoId}/complete`, { title: `Vídeo ${which} ${key}`, durationMilliseconds: 20000 }));
const videoId = upload?.videoId;
await step('conversão do vídeo', async () => {
  for (let i = 0; i < 60; i++) {
    const videos = (await op.get('/api/platform/catalog/videos')).json; const all = Array.isArray(videos) ? videos : videos?.items ?? videos?.videos ?? [];
    const mine = all.map(item => item.video ?? item).find(item => item.id === videoId);
    if (mine && mine.status !== 'Processing' && mine.status !== 'Uploading') return { status: mine.status === 'Ready' ? 200 : 500, text: JSON.stringify(mine), json: mine };
    await sleep(2000);
  }
  return { status: 504, text: 'não ficou pronto em 2 min' };
});
await step('miniatura do vídeo', () => op.put(`/api/platform/catalog/videos/${videoId}/thumbnail`, form({ image: file('capa.jpg', 'image/jpeg') })));
return videoId;
};
ids.videoId = await sendVideo('Um'); const secondVideo = await sendVideo('Dois');
const quiz = title => ({ title, gameType: 'Quiz', countsForRanking: true, difficulty: 'Easy', questions: [
  { text: 'Quando usar o capacete?', options: ['Sempre na obra', 'Nunca', 'Só na chuva'], correctIndex: 0 }, { text: 'Quem apaga o fogo?', options: ['Água em óleo', 'Extintor certo'], correctIndex: 1 }] });
const game = await step('jogo de perguntas', () => op.post('/api/platform/catalog/modules', quiz(`Jogo ${key}`))); ids.moduleId = game?.id;
await step('assunto do jogo', () => op.put(`/api/platform/catalog/modules/${ids.moduleId}/subjects`, { subjectIds: [subject?.id].filter(Boolean) }));
const course = await step('treinamento da operação', () => op.post('/api/platform/catalog/courses', { title: `Treinamento ${key}`, description: 'Feito no ensaio', gamificationEnabled: true })); ids.courseId = course?.id;
await step('capa do treinamento', () => op.put(`/api/platform/catalog/courses/${ids.courseId}/cover`, form({ cover: file('capa.jpg', 'image/jpeg') })));
await step('dias do treinamento', () => op.put(`/api/platform/catalog/courses/${ids.courseId}/days`, { days: [{ title: 'Primeiro dia', date: null, subject: 'EPI', videoIds: [ids.videoId], gameIds: [ids.moduleId] }], endsOn: null, opensByDay: false }));
await step('categoria do treinamento', () => op.put(`/api/platform/catalog/courses/${ids.courseId}/category`, { categoryId: category?.id ?? null }));
await step('publica o treinamento', () => op.put(`/api/platform/catalog/courses/${ids.courseId}`, { title: `Treinamento ${key}`, description: 'Feito no ensaio', gamificationEnabled: true, status: 'Published' }));
await step('oferece pronto', () => op.put(`/api/platform/catalog/courses/${ids.courseId}/ready-sipat`, { ready: true }));
await step('venda no financeiro', () => op.post('/api/platform/finance/sales', { companyId: ids.companyId, day: day(-1), note: 'ensaio', people: 50, received: true, value: 100 }));
await step('pergunta frequente', () => op.post('/api/platform/help/faq', { question: `Como entro? (${key})`, answer: 'Pelo endereço da empresa.', subject: 'cadastro', audience: 'participants', published: true }));

const admin = new Person('administradora', at(key));
await step('login da administradora', () => admin.login(`admin.${key}`, password));
await step('cor, logo e capa da empresa', () => admin.put('/api/tenant/branding/appearance', { primaryColor: '#1d4ed8', secondaryColor: '#f59e0b', logoBase64: fs.readFileSync('/tmp/midia/logo.png').toString('base64'),
  bannerBase64: fs.readFileSync('/tmp/midia/capa.jpg').toString('base64'), removeLogo: false, removeBanner: false }));
await step('unidades', () => admin.post('/api/admin/registry/units', { names: ['Matriz', 'Filial'] }));
await step('setores', () => admin.post('/api/admin/registry/sectors', { names: ['Obra', 'Escritório'] }));
for (const [login, name] of [['bia', 'Bia Souza'], ['caio', 'Caio Lima'], ['davi', 'Davi Rocha']]) await step(`cadastra ${name}`, () => admin.post('/api/admin/users', { displayName: name, initialPassword: password, loginIdentifier: login, role: 'Participant' }));
const registry = (await admin.get('/api/admin/registry')).json; const people = (await admin.get('/api/admin/users/participants')).json;
const roll = Array.isArray(people) ? people : people?.people ?? people?.items ?? people?.participants ?? []; const unit = registry?.units?.find(item => item.name === 'Matriz');
ids.userId = ids.participantId = (roll.find(item => (item.displayName ?? item.name) === 'Bia Souza') ?? roll[0])?.id ?? roll[0]?.userId;
await step('põe as pessoas na unidade', () => admin.put('/api/admin/users/placement', { userIds: roll.map(item => item.id ?? item.userId), field: 'unit', valueId: unit?.id }));
const ready = await step('usa um treinamento pronto', () => admin.post('/api/admin/sipats/from-ready', { courseId: ids.courseId, startsOn: day(0), endsOn: day(20), weekdaysOnly: false, opensByDay: false }));
const sipat = await step('SIPAT própria', () => admin.post('/api/admin/sipats', { title: `SIPAT ${key}`, description: 'Semana do ensaio', startsAt: `${day(0)}T03:00:00Z`, endsAt: `${day(6)}T02:59:59Z`, targets: [] }));
ids.sipatEventId = ids.sipatId = sipat?.id;
await step('dias da SIPAT', () => admin.put(`/api/admin/sipats/${ids.sipatId}/plan`, { days: [0, 1].map(n => ({ title: `Dia ${n + 1}`, date: day(n), subject: 'Segurança', videoIds: [[ids.videoId, secondVideo][n]], gameIds: n ? [] : [ids.moduleId] })), endsOn: day(6), setLimit: true, opensByDay: false }));
await step('publica a SIPAT', () => admin.post(`/api/admin/sipats/${ids.sipatId}/plan/launch`));
if (ready?.id ?? ready?.sipatEventId) await step('publica o pronto', () => admin.post(`/api/admin/sipats/${ready.id ?? ready.sipatEventId}/plan/launch`));

const watch = async (person, whole) => {
  const home = (await person.get('/api/learning/home')).json; const experiences = home?.experiences ?? []; let shown = 0;
  await step(`${person.name}: ${experiences.length} dias`, async () => ({ status: experiences.length ? 200 : 404, text: JSON.stringify(home ?? null).slice(0, 200) }));
  for (const experience of whole ? experiences : experiences.slice(0, 1)) {
    const track = experience.track.id; ids.trackId ??= track;
    for (const lesson of experience.lessons) {
      const at = `/api/learning/tracks/${track}/lessons/${lesson.id}`; ids.lessonId ??= lesson.id; const size = lesson.durationMilliseconds ?? 20000; const say = shown++ ? async (_, run) => (await run()).json : step;
      const play = await say(`${person.name}: abre o vídeo`, () => person.post(`${at}/playback`)); ids.playUrl ??= play?.url;
      for (const [from, to] of whole ? [[0, Math.floor(size / 2)], [Math.floor(size / 2), size]] : [[0, Math.floor(size / 4)]]) { if (size < 60000) await sleep((to - from) / 2 + 300); await say(`${person.name}: assistiu até ${to}`, () => person.post(`${at}/ranges`, { sessionId: play?.sessionId, startMilliseconds: from, endMilliseconds: to, positionMilliseconds: to })); }
      if (!whole) continue;
      await say(`${person.name}: gostei do vídeo`, () => person.put(`${at}/like`, { liked: true }));
      const said = await say(`${person.name}: comenta`, () => person.post(`${at}/comments`, { text: 'Muito bom, gostei da explicação.', parentId: null })); ids.commentId ??= said?.id;
    }
    const activities = (await person.get(`/api/learning/tracks/${track}/activities`)).json?.items ?? [];
    for (const item of whole ? activities : []) {
      const where = `/api/learning/tracks/${track}/activities/${encodeURIComponent(item.id)}`; ids.activityId ??= item.id; const game = item.moduleId ?? item.gameId ?? item.module?.id ?? null; const lesson = item.lessonId ?? null;
      await step(`${person.name}: joga "${item.title ?? item.id}"`, () => person.put(`${where}/outcome`, { outcome: 'completed', ...(lesson ? { lessonId: lesson } : {}), ...(game ? { gameId: game } : {}), score: 50, stars: 2, answers: [{ index: 0, correct: true, chosen: 0 }, { index: 1, correct: false, chosen: 0 }] }));
      await step(`${person.name}: gostei do jogo`, () => person.put(`${where}/reaction`, { liked: true, ...(game ? { gameId: game } : {}) }));
    }
  }
};
const bia = new Person('bia', at(key)); const caio = new Person('caio', at(key));
await step('login da Bia', () => bia.login('bia', password)); await step('login do Caio', () => caio.login('caio', password));
await watch(bia, true); await watch(caio, false);
await step('certificado da Bia', async () => { const done = ((await bia.get('/api/learning/certificates')).json ?? []).find(item => item.isEligible); if (!done) return { status: 404, text: 'nenhum treinamento concluído' }; const answer = await bia.post(`/api/learning/sipats/${done.sipatEventId}/certificate`); ids.certificateId = answer.json?.id; return answer; });
await step('PDF do certificado', async () => { const pdf = await bia.get(`/api/learning/certificates/${ids.certificateId}/pdf`); return { status: pdf.bytes.subarray(0, 4).toString() === '%PDF' ? pdf.status : 500, text: `${pdf.type} ${pdf.bytes.length}` }; });
if (ids.commentId) await step('Caio gosta do comentário', () => caio.put(`/api/learning/comments/${ids.commentId}/like`, { liked: true }));
await step('Bia aceita o chat', () => bia.post('/api/chat/accept')); await step('Caio aceita o chat', () => caio.post('/api/chat/accept'));
const chat = (await bia.get('/api/chat/state')).json; ids.group = chat?.groups?.[0]?.id;
await step('Bia escreve no chat', () => bia.post('/api/chat/messages', { group: ids.group, text: 'Bom dia, pessoal' }));
await step('Caio lê o chat', async () => { const page = await caio.get(`/api/chat/messages?group=${ids.group}`); const last = page.json?.messages?.at(-1)?.id ?? 0; return caio.post('/api/chat/read', { group: ids.group, lastId: last }); });
const help = await step('Bia pede ajuda', () => bia.post('/api/help/requests', { subject: 'video', text: 'O vídeo não abre no meu celular.', page: '/learning', device: 'ensaio' })); ids.helpId = help?.id;
await step('a administradora responde', () => admin.post(`/api/admin/help/requests/${ids.helpId}/messages`, { text: 'Tente de novo agora.' }));
const support = await step('a administradora pede suporte', () => admin.post('/api/admin/help/support', { subject: 'relatorios', text: 'Como tiro o relatório?', page: '/admin/dashboard', device: 'ensaio' })); ids.supportId = support?.id;
await step('a operação responde', () => op.post(`/api/platform/help/requests/${ids.supportId}/messages`, { text: 'Na Visão geral, botão Relatório.' }));
const draw = await step('sorteio', () => admin.post('/api/admin/draws', { sipatEventId: ids.sipatId, mode: 'Company', rule: 'Everyone', chances: 'One', prizes: 1, unitIds: [], prizeNames: ['Cesta'], prizePhotos: [] })); ids.drawId = draw?.id;
await step('sorteia o prêmio', () => admin.post(`/api/admin/draws/${ids.drawId}/rounds/0/pick`)); await step('publica o sorteio', () => admin.post(`/api/admin/draws/${ids.drawId}/publish`));
await step('link de autocadastro', () => admin.get('/api/admin/signup'));
const anyone = new Person('visitante', at('')); 
await step('pedido de orçamento no site', () => anyone.post('/api/site/quote-requests', { name: 'Visitante', email: 'visitante@example.com', company: `Compradora ${key}`, cnpj: '98.765.432/0001-98', plan: 'Ouro', people: 120, value: 1000, number: `ENSAIO-${key}`, delivery: 'pdf', origin: 'planos' }));
await step('pedido de parceria no site', () => anyone.post('/api/site/partner-requests', { name: `Parceira ${key}`, cnpj: '98.765.432/0001-98', key: `parceira-${key}`, managerName: 'Paula', email: `paula.${key}@example.com`, phone: '(47) 99999-0000', password }));
if (key === 'ensaio1') {
  const demo = companies.find(item => item.key === 'microsoft-demo');
  const demoAdmin = new Person('administradora do exemplo', at('microsoft-demo')); await step('login no exemplo (administradora)', () => demoAdmin.login('admin.demo', password));
  const maria = new Person('maria', at('microsoft-demo')); await step('login no exemplo (maria.jose)', () => maria.login('maria.jose', password));
  await watch(maria, false);
  // uma parceira que cuida desta empresa: lê o chat e os comentários dela
  const made = await step('cria a parceira', () => op.post('/api/platform/partners', { name: 'Parceira Um', key: 'parceira1', cnpj: '11.222.333/0001-81', manager: { login: 'gestora.um', name: 'Gina Gestora', password } }));
  const partners = (await op.get('/api/platform/partners')).json; ids.partnerId = made?.id ?? (Array.isArray(partners) ? partners : partners?.partners ?? partners?.items ?? []).find(item => item.key === 'parceira1')?.id;
  await step('põe a empresa com a parceira', () => op.put(`/api/platform/companies/${ids.companyId}/partner`, { partnerId: ids.partnerId }));
  const gina = new Person('gestora da parceira', at('parceira1')); await step('login da parceira', () => gina.login('gestora.um', password));
  save('/tmp/estado.json', { ids, demo: demo?.id, people: [op, admin, bia, caio, demoAdmin, maria, gina].map(person => person.kept()) });
} else save('/tmp/estado2.json', { ids, people: [op, admin, bia, caio].map(person => person.kept()) });
console.log(`${count} passos, ${bad} recusados sem esperar`);
process.exit(bad ? 1 : 0);
