import type { GameModule } from '@/api';
import { shuffled } from './gameKit';
import type { levelOf } from './difficulty';

/** The alternatives each question shows, as their places in it: the easy level leaves out about half of the wrong ones, drawn once per game; the places keep their order. */
export function offeredChoices(questions: GameModule['questions'], level: ReturnType<typeof levelOf>): number[][] {
  return questions.map(item => {
    const all = item.options.map((_, place) => place);
    if (level !== 'Easy' || all.length <= 2) return all;
    const wrong = shuffled(all.length).filter(place => place !== item.correctIndex);
    const kept = new Set([item.correctIndex, ...wrong.slice(0, Math.max(1, Math.ceil(all.length / 2) - 1))]);
    return all.filter(place => kept.has(place));
  });
}
