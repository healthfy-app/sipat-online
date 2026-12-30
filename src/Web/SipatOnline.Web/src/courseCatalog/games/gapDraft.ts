import { limits } from '@/lib/limits';

type Span = [from: number, to: number];
/** A sentence while it is being written: its text, and where in it the word that will be missing is. */
interface GapDraft { text: string; gap: Span | null }

/** The words of a text, without the punctuation around them. */
export const wordsIn = (text: string): Span[] =>
  [...text.matchAll(/[\p{L}\p{N}](?:\S*[\p{L}\p{N}%°ºª])?/gu)].map(({ 0: word, index }) => [index, index + word.length]);

/** The first and the last of the words that are in the gap, by their places in the sentence. */
export function wordsChosen({ text, gap }: GapDraft): Span | null {
  const places = gap ? wordsIn(text).flatMap(([from, to], place) => (from < gap[1] && to > gap[0] ? [place] : [])) : [];
  return places.length ? [places[0], places.at(-1)!] : null;
}

/** The gap made of these words, from the first one to the last. */
function choose(text: string, [first, last]: Span): GapDraft {
  const words = wordsIn(text);
  return { text, gap: [words[first][0], words[last][1]] };
}

/** A sentence as it is kept: the word that is missing goes between brackets. */
export const readGap = (sentence: string): GapDraft => {
  const [from, to] = [sentence.indexOf('['), sentence.indexOf(']') - 1];
  return whole({ text: sentence.replace(/[[\]]/g, ''), gap: from >= 0 && to > from ? [from, to] : null });
};
export const writeGap = ({ text, gap }: GapDraft) => gap ? `${text.slice(0, gap[0])}[${text.slice(...gap)}]${text.slice(gap[1])}` : text;

/** Nobody leaves half a word out: the gap takes the whole of each word it touches. */
function whole(draft: GapDraft): GapDraft {
  const chosen = wordsChosen(draft);
  return chosen ? choose(draft.text, chosen) : { text: draft.text, gap: null };
}

/** The sentence written again: the gap goes with its word, and is gone when the word is. */
export function rewrite({ text, gap }: GapDraft, written: string): GapDraft {
  if (/\[[^[\]]+\]/.test(written)) return readGap(written);
  const now = written.replace(/[[\]]/g, '');
  if (!gap) return { text: now, gap };
  // what changed is between what is the same at the start and what is the same at the end
  const shortest = Math.min(text.length, now.length);
  let start = 0;
  while (start < shortest && text[start] === now[start]) start++;
  let end = 0;
  while (end < shortest - start && text.at(-1 - end) === now.at(-1 - end)) end++;
  const [from, to] = gap;
  const changedTo = text.length - end;
  const grown = now.length - text.length;
  if (start >= to) return whole({ text: now, gap });
  if (changedTo <= from) return whole({ text: now, gap: [from + grown, to + grown] });
  return whole({ text: now, gap: start >= from && changedTo <= to ? [from, to + grown] : null });
}

/** A tap on a word: it is the one missing, or joins the one beside it, or is not missing any more. */
export function tapWord(draft: GapDraft, place: number): GapDraft {
  const [first, last] = wordsChosen(draft) ?? [-2, -2];
  if (place === first && place === last) return { text: draft.text, gap: null };
  const next: Span = place === first - 1 ? [place, last] : place === last + 1 ? [first, place]
    : place === first ? [first + 1, last] : place === last ? [first, last - 1] : [place, place];
  const joined = choose(draft.text, next);
  return joined.gap![1] - joined.gap![0] <= limits.shortText ? joined : choose(draft.text, [place, place]);
}
