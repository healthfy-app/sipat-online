import type { DrillStep } from '@/drill/drillSteps';

/** The step to the trainings a video is in. */
export const usesKind = 'treinamentos';
export const usesStep = (videoId: string): DrillStep => ({ kind: usesKind, about: videoId });
