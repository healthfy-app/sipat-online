import { describe, expect, it } from 'vitest';
import type { GameDifficulty } from '@/api';
import { boardWord } from './boardWord';
import { dealGaps, gapOf } from './gapSentence';
import { buildGrid, lineBetween, nearestEnd, writtenOn } from './wordGrid';

const words = ['CAPACETE', 'EXTINTOR', 'BOTINA', 'LUVA', 'CINTO', 'ALARME', 'MASCARA', 'ERGONOMIA'];

describe('the board of letters', () => {
  it.each<GameDifficulty>(['Easy', 'Medium', 'Hard'])('hides every word where it can be read, at %s', level => {
    for (let game = 0; game < 20; game++) {
      const grid = buildGrid(words, level);
      expect(grid.hidden.map(({ word }) => word).sort()).toEqual([...words].sort());
      expect(grid.letters.flat().join('')).toMatch(/^[A-Z]+$/);
      for (const { word, from, to } of grid.hidden) {
        expect(writtenOn(grid, from, to)[0]).toBe(word);
        // backwards only when it is hard
        if (level !== 'Hard') expect(to.column - from.column >= 0 && (level === 'Medium' || to.row >= from.row)).toBe(true);
      }
    }
  });

  it('takes the finger that wandered off to the nearest line, and never out of the board', () => {
    expect(nearestEnd({ row: 2, column: 2 }, { row: 3, column: 7 }, 10)).toEqual({ row: 2, column: 7 });
    expect(nearestEnd({ row: 1, column: 1 }, { row: 5, column: 4 }, 10)).toEqual({ row: 5, column: 5 });
    expect(nearestEnd({ row: 8, column: 2 }, { row: 9, column: 4 }, 10)).toEqual({ row: 9, column: 3 });
    expect(lineBetween({ row: 3, column: 3 }, { row: 1, column: 1 })).toEqual([{ row: 3, column: 3 }, { row: 2, column: 2 }, { row: 1, column: 1 }]);
  });

  it('writes a word without what a board has no letter for', () => {
    expect(boardWord('Óculos de proteção')).toBe('OCULOSDEPROTECAO');
    expect(boardWord('NR-35')).toBe('NR');
  });
});

describe('a sentence with a word missing', () => {
  it('takes the word between the brackets, when there is one', () => {
    expect(gapOf('Use o [cinto] em altura')).toEqual({ before: 'Use o ', word: 'cinto', after: ' em altura' });
    for (const wrong of ['Sem lacuna', '[tudo]', 'Duas [uma] e [outra]', 'Vazia [ ] aqui', 'Aberta [assim', `Longa [${'a'.repeat(41)}]`]) expect(gapOf(wrong)).toBeNull();
  });

  it.each<[GameDifficulty, number]>([['Easy', 2], ['Medium', 3], ['Hard', 4]])('offers the right word among others of the game, at %s', (level, offered) => {
    const rounds = dealGaps(['Use o [cinto]', 'Use a [luva]', 'Calce a [botina]', 'Ponha o [Cinto] já', 'Leia a [placa]'], level);
    expect(rounds).toHaveLength(5);
    for (const round of rounds) {
      expect(round.offered).toHaveLength(offered);
      expect(round.offered).toContain(round.word);
      expect(new Set(round.offered.map(word => word.toLowerCase())).size).toBe(offered);
    }
  });
});
