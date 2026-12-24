import type { CommentDesk, CommentMuted, CommentView, ModeratedComment } from '@/api';

const ago = (hours: number): string => new Date(Date.now() - hours * 3_600_000).toISOString();
type Said = Partial<ModeratedComment> & Pick<ModeratedComment, 'video' | 'body'>;
const one = (id: number, author: string, unit: string, hours: number, said: Said): ModeratedComment => ({
  id, authorId: `sample-${author}`, author, picture: null, unit, mine: false, fromOperation: false, fromCompany: false, muted: false, sentAt: ago(hours),
  training: 'SIPAT 2026', removed: false, removedBy: null, hidden: false, preserved: false, reports: [], parent: null, replies: [], ...said,
});

const all = (): ModeratedComment[] => [
  one(9, 'Maria Aparecida', 'Fábrica', 1, { video: 'Boa postura no trabalho', body: 'Depois desse vídeo arrumei a altura da minha bancada. Fez muita diferença no fim do dia!',
    replies: [one(10, 'Administração', 'Escritório', 0.4, { video: 'Boa postura no trabalho', body: 'Que bom, Maria! Vamos levar a ideia para as outras linhas.', fromCompany: true, mine: true })],
  }),
  one(8, 'João Carlos', 'Expedição', 3, { video: 'Uso correto do EPI', body: 'A luva nova já chegou para o turno da noite?' }),
  one(7, 'Beatriz Souza', 'Fábrica', 6, { video: 'Mente em equilíbrio', body: 'Gostei da respiração de um minuto. A turma toda fez junto antes de começar.' }),
  one(6, 'Leandro Dias', 'Manutenção', 22, { video: 'Riscos elétricos', body: 'Onde pego o cadeado de bloqueio quando o almoxarifado está fechado?' }),
  one(5, 'Ana Lima', 'Escritório', 30, { video: 'Sono e segurança', body: 'Nunca tinha pensado que dormir mal também é risco de acidente.' }),
];
const reported = (): ModeratedComment[] => [
  one(4, 'Colaborador', 'Expedição', 5, { video: 'Uso correto do EPI', body: 'Comentário com palavra ofensiva a um colega.', hidden: true, preserved: true, reports: ['assedio'] }),
];
const removed = (): ModeratedComment[] => [
  one(3, 'Colaborador', 'Fábrica', 50, { video: 'Direção defensiva', body: 'Propaganda de venda de celular.', removed: true, removedBy: 'Administração' }),
];

export const sampleMuted = (): CommentMuted[] => [{ userId: 'sample-muted', name: 'Colaborador da Expedição', mutedAt: ago(50) }];

/** What the page of comments would be: made-up people, to try the tabs, the search and the answers. Nothing of it is kept. */
export function sampleDesk(view: CommentView, search: string): CommentDesk {
  const questions = all().filter(item => item.body.includes('?'));
  const shown = { all: all(), questions, reported: reported(), removed: removed() }[view];
  const term = search.toLocaleLowerCase('pt-BR');
  return {
    enabled: true, operation: false, trainings: [], more: false, counts: { all: all().length, questions: questions.length, reported: 1, removed: 1 },
    items: term ? shown.filter(item => `${item.author} ${item.body} ${item.video}`.toLocaleLowerCase('pt-BR').includes(term)) : shown,
  };
}
