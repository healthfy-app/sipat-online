import { describe, expect, it } from 'vitest';
import type { GameContent, GameModule, GamificationGameType } from '@/api';
import { isPlayable } from '@/games/isPlayable';
import { contentOf, noContent } from './gameContent';
import { remakesOf } from './remakes';

const game = (gameType: GamificationGameType, content: Partial<GameContent>, questions: GameModule['questions'] = []): GameModule =>
  ({ id: 'g', title: 'Jogo', gameType, questions, content: { ...noContent, ...content }, createdAt: '', usageCount: 0 });
const kinds = (from: GameModule) => remakesOf(from).map(({ gameType }) => gameType);

const cards = [{ text: 'Usar o cinto', safe: true, explanation: 'Segura a queda.', number: 4 }, { text: 'Correr na escada', safe: false, explanation: null }, { text: 'Avisar', safe: true, explanation: null }];
const pairs = [{ first: 'Óculos', second: 'Protege os olhos' }, { first: 'Luva de raspa', second: 'Protege as mãos' }, { first: 'Protetor auricular de espuma', second: 'Protege os ouvidos' }, { first: 'oculos', second: 'Repetido no quadro' }];

describe('another game with the content of one', () => {
  it('offers each kind the content is enough for, never its own', () => {
    expect(kinds(game('SafeOrRisky', { cards }))).toEqual(['RiskCut', 'Sorting']);
    expect(kinds(game('RiskCut', { cards }))).toEqual(['SafeOrRisky', 'Sorting']);
    expect(kinds(game('SafeOrRisky', { cards: cards.filter(card => card.safe) }))).toEqual([]);
    expect(kinds(game('Memory', { pairs }))).toEqual(['WordSearch', 'SecretWord', 'FillGap', 'Quiz']);
    expect(kinds(game('FillGap', { items: ['Use o [cinto]', 'Calce a [botina]'] }))).toEqual(['WordSearch', 'SecretWord']);
    expect(kinds(game('Sorting', { groups: [{ label: 'Papel', items: ['Jornal'] }, { label: 'Vidro', items: ['Pote', 'Garrafa'] }] }))).toEqual(['Quiz']);
    expect(kinds(game('Puzzle', { imageUrl: '/a.png' }))).toEqual([]);
  });

  it('gives games that can be played, with the words that fit on the board and one place for each', () => {
    for (const from of [game('SafeOrRisky', { cards }), game('Memory', { pairs }), game('FillGap', { items: ['Use o [cinto]', 'Calce a [botina]', 'Leia a [placa]'] })]) {
      for (const remake of remakesOf(from)) expect(isPlayable({ ...from, ...remake }), remake.gameType).toBe(true);
    }
    const words = remakesOf(game('Memory', { pairs })).find(({ gameType }) => gameType === 'WordSearch')!.content!.pairs!;
    expect(words.map(({ first }) => first)).toEqual(['Óculos', 'Luva de raspa']);
  });

  it('asks with the right answer in a different place each time', () => {
    const { questions } = remakesOf(game('Memory', { pairs })).at(-1)!;
    expect(questions.map(({ options, correctIndex }) => options[correctIndex])).toEqual(pairs.map(({ second }) => second));
    expect(questions.map(({ correctIndex }) => correctIndex)).toEqual([0, 1, 2, 3]);
    for (const { options } of questions) expect(new Set(options).size).toBe(4);
  });
});

describe('what is kept of a game', () => {
  it('is only what its kind is made of, without what was left empty', () => {
    const written: GameContent = { ...noContent, items: [' Use o [cinto] ', ''], pairs: [{ first: ' Luva ', second: 'Protege' }, { first: '', second: '' }], cards, groups: [{ label: ' Papel ', items: ['Jornal ', ''] }] };
    expect(contentOf('FillGap', written)).toEqual({ ...noContent, items: ['Use o [cinto]'] });
    expect(contentOf('Memory', written)).toEqual({ ...noContent, pairs: [{ first: 'Luva', second: 'Protege' }] });
    expect(contentOf('Sorting', written)).toEqual({ ...noContent, groups: [{ label: 'Papel', items: ['Jornal'] }] });
    expect(contentOf('RiskCut', written)).toEqual({ ...noContent, cards });
    expect(contentOf('Quiz', written)).toBeNull();
  });
});
