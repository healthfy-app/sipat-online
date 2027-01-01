import type { DrillStep } from '@/drill/drillSteps';

/** The two numbers of a game of the library, by the names the address gives them: the trainings it is in and who played it. */
export const usedKind = 'usado';
export const playedKind = 'jogaram';
export const usedStep = (gameId: string): DrillStep => ({ kind: usedKind, about: gameId });
export const playedStep = (gameId: string): DrillStep => ({ kind: playedKind, about: gameId });
