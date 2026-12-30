import type { GameModule } from '@/api';
import { wordsOf } from './words/boardWord';
import { gapOf } from './words/gapSentence';

type Written = Pick<GameModule, 'gameType' | 'questions' | 'content'>;

const hasQuestions = ({ questions }: Written) => questions.length > 0;
const hasCards = ({ content }: Written) => !!content?.cards?.some(card => card.text.trim());
const hasWords = (module: Written) => wordsOf(module).length > 0;

/** What each kind is played with. */
const needs: Record<GameModule['gameType'], (module: Written) => boolean> = {
  Quiz: hasQuestions,
  Scenario: hasQuestions,
  RiskSpotting: ({ content }) => !!content?.imageUrl && !!content.risks?.length,
  Memory: ({ content }) => !!content?.pairs?.length,
  Puzzle: ({ content }) => !!content?.imageUrl,
  Ordering: ({ content }) => (content?.items?.length ?? 0) >= 2,
  SafeOrRisky: hasCards,
  RiskCut: hasCards,
  Sorting: ({ content }) => (content?.groups?.filter(group => group.items.length).length ?? 0) >= 2,
  FillGap: ({ content }) => !!content?.items?.some(gapOf),
  WordSearch: hasWords,
  SecretWord: hasWords,
};

/** Whether a game has what its kind is played with: a draft being tried out may not. */
export function isPlayable(module: Written) {
  return needs[module.gameType](module);
}
