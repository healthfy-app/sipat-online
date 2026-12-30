import type { GameDifficulty } from '@/api';

export interface Cell { row: number; column: number }
export interface HiddenWord { word: string; from: Cell; to: Cell }
export interface WordGrid { size: number; letters: string[][]; hidden: HiddenWord[] }

type Step = readonly [rows: number, columns: number];
const flat: Step[] = [[0, 1], [1, 0]];
const slanted: Step[] = [...flat, [1, 1], [-1, 1]];
const ways: Record<GameDifficulty, Step[]> = {
  Easy: flat,
  Medium: slanted,
  // backwards too
  Hard: slanted.flatMap(([rows, columns]): Step[] => [[rows, columns], [-rows, -columns]]),
};
/** The letters between the words, the common ones more often. Without C, U and X, chance hardly writes a rude word. */
const filling = 'aaaabdeeeefghiiijlmnoooopqrrssttvz'.toUpperCase();
const oneOf = <T,>(all: ArrayLike<T>) => all[Math.floor(Math.random() * all.length)];

/**
 * Hides the words in a square of letters. The longest go first, for the short ones to fit around them. The square grows a
 * little before a word is left out for want of room.
 */
export function buildGrid(words: string[], level: GameDifficulty): WordGrid {
  const ordered = [...words].sort((first, second) => second.length - first.length);
  const letters = ordered.reduce((sum, word) => sum + word.length, 0);
  const least = Math.max(7, ordered[0]?.length ?? 0, Math.ceil(Math.sqrt(letters * 1.7)));
  let best: WordGrid = { size: least, letters: [], hidden: [] };
  for (let attempt = 0; attempt < 36 && best.hidden.length < ordered.length; attempt++) {
    const grid = hide(ordered, least + Math.floor(attempt / 12), ways[level]);
    if (grid.hidden.length > best.hidden.length) best = grid;
  }
  return { ...best, letters: best.letters.map(row => row.map(letter => letter || oneOf(filling))) };
}

function hide(words: string[], size: number, steps: Step[]): WordGrid {
  const letters = Array.from({ length: size }, () => Array<string>(size).fill(''));
  return { size, letters, hidden: words.map(word => put(word, letters, steps)).filter(item => item !== null) };
}

/** Writes the word where it fits, crossing others at a letter they share; null when no such place came up. */
function put(word: string, letters: string[][], steps: Step[]): HiddenWord | null {
  const size = letters.length;
  const last = word.length - 1;
  const starts = Array.from({ length: size }, (_, place) => place);
  for (let attempt = 0; attempt < 140; attempt++) {
    const [rows, columns] = oneOf(steps);
    const from = { row: oneOf(starts), column: oneOf(starts) };
    const to = { row: from.row + rows * last, column: from.column + columns * last };
    if (!isInside(to, size)) continue;
    const cells = lineBetween(from, to);
    if (cells.some(({ row, column }, at) => letters[row][column] && letters[row][column] !== word[at])) continue;
    cells.forEach(({ row, column }, at) => { letters[row][column] = word[at]; });
    return { word, from, to };
  }
  return null;
}

const isInside = ({ row, column }: Cell, size: number) => row >= 0 && row < size && column >= 0 && column < size;

/** The cells from one to the other, both of them in a line along, down or slanted. */
export function lineBetween(from: Cell, to: Cell): Cell[] {
  const rows = to.row - from.row;
  const columns = to.column - from.column;
  const length = Math.max(Math.abs(rows), Math.abs(columns));
  return Array.from({ length: length + 1 }, (_, at) => ({ row: from.row + Math.sign(rows) * at, column: from.column + Math.sign(columns) * at }));
}

/** Where a finger that wandered off a line meant to be: the end of the nearest of the eight lines, inside the square. */
export function nearestEnd(from: Cell, to: Cell, size: number): Cell {
  const rows = to.row - from.row;
  const columns = to.column - from.column;
  if (rows === 0 && columns === 0) return from;
  const turn = Math.round(Math.atan2(rows, columns) / (Math.PI / 4)) * (Math.PI / 4);
  const down = Math.round(Math.sin(turn));
  const along = Math.round(Math.cos(turn));
  const at = (length: number): Cell => ({ row: from.row + down * length, column: from.column + along * length });
  let length = Math.max(Math.abs(rows), Math.abs(columns));
  while (!isInside(at(length), size)) length--;
  return at(length);
}

/** What is written along a line, both ways: a word is found from whichever end it is drawn. */
export function writtenOn({ letters }: WordGrid, from: Cell, to: Cell): [string, string] {
  const read = lineBetween(from, to).map(({ row, column }) => letters[row][column]);
  return [read.join(''), read.reverse().join('')];
}
