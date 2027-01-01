import type { DrillStep } from '@/drill/drillSteps';

/** The step from how much a subject is asked about to the requests of it. */
export const subjectKind = 'assunto';
export const subjectStep = (subject: string): DrillStep => ({ kind: subjectKind, about: subject });
