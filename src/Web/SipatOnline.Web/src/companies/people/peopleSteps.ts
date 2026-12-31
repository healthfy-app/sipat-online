import type { DrillStep } from '@/drill/drillSteps';

/** The way from a count of people of many companies: the companies it adds up, by whose they are, and the people of one. */
export const [groupKind, companyKind] = ['participantes', 'empresa'];
export const groupStep = (about?: string): DrillStep => ({ kind: groupKind, about });
export const companyStep = (companyId: string): DrillStep => ({ kind: companyKind, about: companyId });
