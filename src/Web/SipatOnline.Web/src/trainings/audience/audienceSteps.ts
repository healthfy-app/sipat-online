import type { DrillStep } from '@/drill/drillSteps';

/** The steps from the two numbers of an audience: who receives, and who is left out only for having no unit or no sector. */
export const receivingStep: DrillStep = { kind: 'recebem' };
export const leftOutStep: DrillStep = { kind: 'sem-lugar' };
