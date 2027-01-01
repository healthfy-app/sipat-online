import { NO_UNIT, type CompanyRankingGroup } from '@/api';
import type { DrillStep } from '@/drill/drillSteps';

/** The numbers of the ranking, by the name the address gives them. */
export type RankingNumber = 'pessoas' | 'jogaram' | 'jogos' | 'pontos' | 'estrelas' | 'sem-pontos';

/** The step to who is in a number: of the whole page or, with a line of the tables, of that unit or sector. */
export const rankingKind = 'ranking';
export const rankingStep = (number: RankingNumber, group?: Pick<CompanyRankingGroup, 'unitId' | 'sectorId'>): DrillStep =>
  ({ kind: rankingKind, about: group ? [number, group.unitId ?? NO_UNIT, group.sectorId].filter(Boolean).join('_') : number });

/** The step to who played a game. */
export const gameKind = 'jogo';
export const gameStep = (gameId: string): DrillStep => ({ kind: gameKind, about: gameId });
