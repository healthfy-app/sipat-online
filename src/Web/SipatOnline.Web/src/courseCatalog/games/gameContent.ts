import type { GameContent, GamificationGameType } from '@/api';

export const usesQuestions = (type: GamificationGameType) => type === 'Quiz' || type === 'Scenario';

/** What the form of a new game has to show, whatever its kind. */
const emptyContent: GameContent = {
  imageUrl: '', items: ['', '', ''], pairs: Array.from({ length: 3 }, () => ({ first: '', second: '' })), risks: [], columns: 2,
  cards: [{ text: '', safe: false, explanation: '' }, { text: '', safe: true, explanation: '' }, { text: '', safe: false, explanation: '' }],
  groups: [{ label: '', items: [] }, { label: '', items: [] }],
};
/** The content of a game with nothing in it: each kind fills in what is its own. */
export const noContent: GameContent = { imageUrl: null, items: null, pairs: null, risks: null, columns: 2, cards: null, groups: null };

const some = <T,>(list: T[] | null | undefined, otherwise: T[] | null | undefined) => list?.length ? list : otherwise ?? null;

/** The content of a game with, for what it does not have, something to be written on. */
export const contentToEdit = (content: GameContent | null | undefined): GameContent => ({
  ...emptyContent, ...content,
  items: some(content?.items, emptyContent.items), pairs: some(content?.pairs, emptyContent.pairs),
  cards: some(content?.cards, emptyContent.cards), groups: some(content?.groups, emptyContent.groups),
});

const tidy = (lines: string[] | null | undefined) => (lines ?? []).map(line => line.trim()).filter(Boolean);
/** The pairs that were written, and of each its picture only in the game that shows it. */
const tidyPairs = (pairs: GameContent['pairs'], pictured: boolean) => (pairs ?? [])
  .map(({ first, second, imageUrl }) => ({ first: first.trim(), second: second.trim(), ...(pictured && imageUrl?.trim() ? { imageUrl: imageUrl.trim() } : {}) }))
  .filter(({ first, second }) => first || second);

/** What is kept of what was written: only what this kind of game is made of, without the spaces and the lines left empty. */
export function contentOf(type: GamificationGameType, content: GameContent): GameContent | null {
  if (usesQuestions(type)) return null;
  const imageUrl = content.imageUrl?.trim() ?? null;
  switch (type) {
    case 'Puzzle': return { ...noContent, imageUrl, columns: content.columns };
    case 'RiskSpotting': return { ...noContent, imageUrl, risks: content.risks };
    case 'Ordering': case 'FillGap': return { ...noContent, items: tidy(content.items) };
    case 'Memory': return { ...noContent, pairs: tidyPairs(content.pairs, true) };
    case 'WordSearch': case 'SecretWord': return { ...noContent, pairs: tidyPairs(content.pairs, false) };
    case 'Sorting': return { ...noContent, groups: (content.groups ?? []).map(({ label, items }) => ({ label: label.trim(), items: tidy(items) })) };
    default: return { ...noContent, cards: (content.cards ?? []).map(card => ({ ...card, text: card.text.trim(), explanation: card.explanation?.trim() || null })) };
  }
}
