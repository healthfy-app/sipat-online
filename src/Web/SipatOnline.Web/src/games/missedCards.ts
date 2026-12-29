import type { GameModule } from '@/api';
import type { GameAnswer, GameReview } from './gameKit';

/** The situations judged wrong, each with what it was and why: to be read again at the end. */
export function missedCards(module: GameModule, answers: GameAnswer[]): GameReview[] {
  const cards = module.content?.cards ?? [];
  return answers.filter(answer => !answer.correct).map(({ index }) => {
    const { text, safe, explanation } = cards[index];
    return { asked: text, right: safe ? 'É seguro.' : 'É arriscado.', ours: true, why: explanation };
  });
}
