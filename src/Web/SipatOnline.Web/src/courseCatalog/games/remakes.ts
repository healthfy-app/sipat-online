import type { GameContent, GameModule, GameQuestion, GamificationGameType } from '@/api';
import { boardWord, fitsOnBoard } from '@/games/words/boardWord';
import { gapOf, isSameWord } from '@/games/words/gapSentence';
import { limits } from '@/lib/limits';
import { noContent } from './gameContent';

/** What a new game starts with when it is made of what another one has. */
interface Remake { gameType: GamificationGameType; questions: GameQuestion[]; content: GameContent | null }
type Pair = NonNullable<GameContent['pairs']>[number];

const made = (gameType: GamificationGameType, content: Partial<GameContent>): Remake => ({ gameType, questions: [], content: { ...noContent, ...content } });

/** Every other game that can be made of what this one has, to be looked over in the form before it is saved. */
export function remakesOf({ gameType, questions, content }: GameModule): Remake[] {
  return sourcesOf(gameType, questions, content).filter(remake => remake.gameType !== gameType);
}

function sourcesOf(gameType: GamificationGameType, questions: GameQuestion[], content: GameModule['content']): Remake[] {
  switch (gameType) {
    case 'SafeOrRisky': case 'RiskCut': return ofSituations(content?.cards ?? []);
    case 'Memory': case 'WordSearch': case 'SecretWord': return ofPairs(content?.pairs ?? []);
    case 'FillGap': return ofSentences(content?.items ?? []);
    case 'Sorting': return ofGroups(content?.groups ?? []);
    case 'Quiz': case 'Scenario': return ofWords(questions.map(({ text, options, correctIndex }) => ({ first: options[correctIndex], second: text })));
    default: return [];
  }
}

function ofSituations(all: NonNullable<GameContent['cards']>): Remake[] {
  const cards = all.map(({ text, safe, explanation }) => ({ text, safe, explanation }));
  const groups = [{ label: 'Seguro', safe: true }, { label: 'Arriscado', safe: false }]
    .map(({ label, safe }) => ({ label, items: cards.filter(card => card.safe === safe).map(({ text }) => text) }));
  const hasBoth = groups.every(({ items }) => items.length > 0);
  return [made('SafeOrRisky', { cards }), ...(hasBoth ? [made('RiskCut', { cards }), made('Sorting', { groups })] : [])];
}

function ofPairs(pairs: Pair[]): Remake[] {
  const sentences = pairs.filter(({ first, second }) => first.length <= limits.shortText && first.length + second.length + 4 <= limits.gameText);
  return [
    ...(pairs.length >= limits.fewestPieces ? [made('Memory', { pairs })] : []),
    ...ofWords(pairs),
    ...(sentences.length >= limits.fewestPieces ? [made('FillGap', { items: sentences.map(({ first, second }) => `${second}: [${first}]`) })] : []),
    ...asking(pairs.map(({ first, second }) => ({ text: `O que combina com “${first}”?`, right: second }))),
  ];
}

function ofSentences(items: string[]): Remake[] {
  const gaps = items.map(gapOf).filter(gap => gap !== null).map(({ before, word, after }) => ({ word, sentence: `${before}____${after}` }));
  const pairs = gaps.map(({ word, sentence }) => ({ first: word, second: sentence }));
  return [...ofWords(pairs), ...asking(gaps.map(({ word, sentence }) => ({ text: sentence, right: word })))];
}

function ofGroups(groups: NonNullable<GameContent['groups']>): Remake[] {
  const options = groups.map(({ label }) => label);
  const questions = groups.flatMap(({ items }, correctIndex) => items.map(card => ({ text: `Em qual grupo fica “${card}”?`, options, correctIndex })));
  return questions.length ? [{ gameType: 'Quiz', questions: questions.slice(0, limits.gameQuestions), content: null }] : [];
}

/** The games of letters, of the pairs whose first side is a word that fits on a board. */
function ofWords(pairs: Pair[]): Remake[] {
  const written = pairs.map(({ first }) => boardWord(first));
  const words = pairs.filter(({ second }, place) => second.length <= limits.gameText && fitsOnBoard(written[place]) && written.indexOf(written[place]) === place).slice(0, limits.mostPieces);
  // a picture belongs to the cards of the memory game: the games of letters take the words only
  const plain = words.map(({ first, second }) => ({ first, second }));
  return plain.length >= limits.fewestPieces ? [made('WordSearch', { pairs: plain }), made('SecretWord', { pairs: plain })] : [];
}

/** How many alternatives a question made here has, when there are enough of them. */
const alternatives = 4;
/** A quiz in which what is wrong for a question is what is right for the others; the right one is not always in the same place. */
function asking(facts: { text: string; right: string }[]): Remake[] {
  const answers = facts.map(({ right }) => right).filter((right, place, all) => all.findIndex(other => isSameWord(other, right)) === place);
  if (answers.length < 3) return [];
  const questions = facts.map(({ text, right }, place) => {
    const at = answers.findIndex(other => isSameWord(other, right));
    // the ones after it, going around the list
    const options = Array.from({ length: Math.min(alternatives, answers.length) - 1 }, (_, step) => answers[(at + step + 1) % answers.length]);
    const correctIndex = place % (options.length + 1);
    options.splice(correctIndex, 0, right);
    return { text, options, correctIndex };
  });
  return [{ gameType: 'Quiz', questions, content: null }];
}
