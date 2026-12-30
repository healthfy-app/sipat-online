import type { GameDifficulty } from '@/api';
import { limits } from '@/lib/limits';
import { shuffled } from '../gameKit';

/** A sentence with a word missing: what comes before it, the word, and what comes after. */
interface Gap { before: string; word: string; after: string }

/** The word that is missing is written between brackets; null when there is not exactly one, or when it is the whole sentence (GapSentence, on the server). */
export function gapOf(sentence: string): Gap | null {
  const [, before, word, after] = /^([^[\]]*)\[([^[\]]+)\]([^[\]]*)$/.exec(sentence) ?? [];
  const missing = word?.trim();
  if (!missing || missing.length > limits.shortText || !(before + after).trim()) return null;
  return { before, word: missing, after };
}

export const isSameWord = (first: string, second: string) => first.toLowerCase() === second.toLowerCase();

/**
 * How a word is written among the ones to choose from. The one that begins its sentence has a capital letter only for
 * that, and the capital would tell which one it is: there it is written as the others are. Acronyms keep theirs.
 */
const onTile = ({ before, word }: Gap) => !before.trim() && word.slice(1) === word.slice(1).toLowerCase() ? word[0].toLowerCase() + word.slice(1) : word;

const choices: Record<GameDifficulty, number> = { Easy: 2, Medium: 3, Hard: 4 };
/** The sentences in the order of this try, each with the words to choose from: its own and some of the others'. */
export function dealGaps(sentences: string[], level: GameDifficulty): (Gap & { offered: string[] })[] {
  const gaps = sentences.map(gapOf).filter(gap => gap !== null);
  const words = gaps.map(onTile).filter((word, place, all) => all.findIndex(other => isSameWord(other, word)) === place);
  return shuffled(gaps.length).map(place => {
    const gap = gaps[place];
    const others = words.filter(word => !isSameWord(word, gap.word));
    const wrong = shuffled(others.length).slice(0, choices[level] - 1).map(at => others[at]);
    const offered = [onTile(gap), ...wrong];
    return { ...gap, offered: shuffled(offered.length).map(at => offered[at]) };
  });
}
