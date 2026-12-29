import type { GameModule } from '@/api';
import { limits } from '@/lib/limits';
import { shuffled } from '../gameKit';

/** A word as it goes on a board: capital letters alone, without accents, spaces or hyphens (BoardWord, on the server). */
export const boardWord = (word: string) => word.normalize('NFD').replace(/[^a-zA-Z]/g, '').toUpperCase();
/** Whether a word, as it goes on a board, fits there. */
export const fitsOnBoard = (word: string) => word.length >= limits.fewestLetters && word.length <= limits.mostLetters;

/** A word of a game: as it goes on the board, as it is written, and what it means. */
export interface AskedWord { word: string; shown: string; hint: string }

export const wordsOf = (module: Pick<GameModule, 'content'>): AskedWord[] => (module.content?.pairs ?? [])
  .map(({ first, second }) => ({ word: boardWord(first), shown: first.trim(), hint: second.trim() })).filter(({ word }) => fitsOnBoard(word));

/** The words of one try, drawn by chance: a longer list gives others the next time. */
export function dealtWords(module: GameModule, most: number) {
  const words = wordsOf(module);
  return shuffled(words.length).slice(0, most).map(place => words[place]);
}
