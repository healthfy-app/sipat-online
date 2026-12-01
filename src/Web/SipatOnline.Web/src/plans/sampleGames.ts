import type { GameModule } from '@/api';

const game = (id: string, title: string, over: Partial<GameModule>): GameModule => ({
  id, title, gameType: 'Quiz', questions: [], createdAt: '2026-01-01T00:00:00Z', usageCount: 0, content: null, countsForRanking: true, difficulty: 'Easy', ...over,
});
const content = (over: Partial<NonNullable<GameModule['content']>>): NonNullable<GameModule['content']> => ({ imageUrl: null, items: null, pairs: null, risks: null, columns: 3, cards: null, ...over });

/** Games to try before having them: they play as any other, and nothing of them is kept. */
export const sampleGames: GameModule[] = [
  game('sample-quiz', 'Quiz: antes de começar o serviço', {
    questions: [
      { text: 'Você vai trocar a lâmpada de uma máquina. O que vem primeiro?', options: ['Desligar e bloquear a energia', 'Subir na escada', 'Pedir a um colega para segurar a lâmpada'], correctIndex: 0 },
      { text: 'O capacete está trincado. O que fazer?', options: ['Usar só hoje', 'Colar com fita', 'Trocar antes de entrar na área'], correctIndex: 2 },
      { text: 'Quem pode parar uma tarefa que está perigosa?', options: ['Só o chefe', 'Qualquer pessoa', 'Só a CIPA'], correctIndex: 1 },
    ],
  }),
  game('sample-judge', 'Seguro ou arriscado?', {
    gameType: 'SafeOrRisky',
    content: content({
      cards: [
        { text: 'Levantar a caixa dobrando os joelhos, com a carga perto do corpo.', safe: true, explanation: 'As pernas fazem a força e a coluna fica protegida.' },
        { text: 'Passar por baixo da carga que o guindaste está levando.', safe: false, explanation: 'Ninguém fica nem passa embaixo de carga suspensa.' },
        { text: 'Responder à mensagem do celular enquanto dirige a empilhadeira.', safe: false, explanation: 'Dois segundos de distração bastam para um acidente.' },
        { text: 'Avisar o encarregado sobre o piso molhado e sinalizar o lugar.', safe: true, explanation: 'Sinalizar protege quem vem depois de você.' },
      ],
    }),
  }),
  game('sample-memory', 'Memória dos EPIs', {
    gameType: 'Memory',
    content: content({
      pairs: [
        { first: 'Barulho alto', second: 'Protetor auricular' },
        { first: 'Produto químico', second: 'Luva de borracha' },
        { first: 'Faísca', second: 'Óculos de proteção' },
        { first: 'Altura', second: 'Cinto de segurança' },
      ],
    }),
  }),
];
