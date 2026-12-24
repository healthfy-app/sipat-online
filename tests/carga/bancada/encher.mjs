// Pede uma rota sem parar, com 16 pessoas, para o perfil: node encher.mjs <rota> <segundos>
import { EMPRESA, Pessoa } from './pessoa.mjs';

const [rota, segundos] = process.argv.slice(2);
const SENHA = process.env.SENHA;
const admin = rota === 'participacao';
const turma = Array.from({ length: admin ? 3 : 16 }, () => new Pessoa(EMPRESA));
await Promise.all(turma.map((pessoa, i) => pessoa.entrar(admin ? 'admin' : `pessoa${50 + i * 100}`, SENHA)));
const casa = admin ? null : await turma[0].json('GET', '/api/learning/home');
const dia = casa?.experiences.find(item => item.lessons.some(aula => !aula.isBonus && !aula.isCompleted)) ?? casa?.experiences[0];
const aula = dia?.lessons.find(item => !item.isBonus);
const sessoes = rota === 'trecho' ? await Promise.all(turma.map(pessoa => pessoa.json('POST', `/api/learning/tracks/${dia.track.id}/lessons/${aula.id}/playback`, {}))) : [];
const pedidos = {
  inicio: pessoa => pessoa.pedir('GET', '/api/learning/home'),
  dia: pessoa => pessoa.pedir('GET', `/api/learning/tracks/${dia.track.id}`),
  trecho: (pessoa, i, vez) => pessoa.pedir('POST', `/api/learning/tracks/${dia.track.id}/lessons/${aula.id}/ranges`,
    { sessionId: sessoes[i].sessionId, startMilliseconds: vez * 20, endMilliseconds: vez * 20 + 20, positionMilliseconds: vez * 20 + 20 }),
  chat: pessoa => pessoa.pedir('GET', '/api/chat/state'),
  sessao: pessoa => pessoa.pedir('GET', '/api/identity/session'),
  participacao: pessoa => pessoa.pedir('GET', '/api/admin/learning/participation?table=true'),
};
const fim = Date.now() + Number(segundos) * 1000;
let feitas = 0, erradas = 0;
await Promise.all(turma.map(async (pessoa, i) => {
  for (let vez = 0; Date.now() < fim; vez++) if ((await pedidos[rota](pessoa, i, vez)).status < 400) feitas++; else erradas++;
}));
console.log(`${rota}: ${(feitas / segundos).toFixed(0)} por segundo, ${erradas} erradas`);
process.exit(0);
