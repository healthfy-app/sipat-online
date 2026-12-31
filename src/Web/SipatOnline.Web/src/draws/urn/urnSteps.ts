import type { DrillStep } from '@/drill/drillSteps';

/** The step to who is in the urn of a draw that started; with a round, to who can still be drawn in it. */
export const urnKind = 'urna';
export const urnStep = (drawId: string, round?: number): DrillStep => ({ kind: urnKind, about: round === undefined ? drawId : `${drawId}_${round}` });

/** The step to who would be in the urn of a draw that is only being chosen. */
export const urnAheadStep: DrillStep = { kind: 'urna-hoje' };
