import type { DrillStep } from '@/drill/drillSteps';

/** The step of one person: the last of nearly every way. */
export const personKind = 'pessoa';
export const personStep = (id: string): DrillStep => ({ kind: personKind, about: id });

/** What goes under a person's name. */
export const loginLine = (login: string) => `Login ${login}`;
