import type { DrillStep } from '@/drill/drillSteps';

/** The step of one person: the last of nearly every way. A page of many companies says whose they are. */
export const personKind = 'pessoa';
export const personStep = (id: string, companyId?: string): DrillStep => ({ kind: personKind, about: companyId ? `${id}_${companyId}` : id });

/** What goes under a person's name. */
export const loginLine = (login: string) => `Login ${login}`;
