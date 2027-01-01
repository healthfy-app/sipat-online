import type { DrillStep } from '@/drill/drillSteps';

/** From the operation's list of partners: who manages one. */
export const managersKind = 'gestores';
export const managersStep = (partnerId: string): DrillStep => ({ kind: managersKind, about: partnerId });

/** From a training of a partner's company: the people each of its two numbers counts. */
export const [finishedKind, receivedKind] = ['concluiram', 'receberam'];
