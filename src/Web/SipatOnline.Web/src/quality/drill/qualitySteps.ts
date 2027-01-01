import type { QualityCut, QualityTrait } from '@/api';
import type { DrillStep } from '@/drill/drillSteps';

/** The step to the people behind a number of the page: of everything, only with a trouble, or of one group of the charts. */
export const viewersKind = 'assistiram';
export const viewersStep = ({ by, of, trouble }: QualityCut = {}): DrillStep => ({ kind: viewersKind, about: [by ?? '', trouble ?? '', of ?? ''].join('_') });

const traits: readonly string[] = ['connection', 'device', 'quality', 'day', 'delivery', 'hour', 'video'] satisfies QualityTrait[];
const isTrait = (word: string): word is QualityTrait => traits.includes(word);

export function cutOf(about: string): QualityCut {
  const [by, trouble, ...of] = about.split('_');
  return { ...(isTrait(by) && { by, of: of.join('_') || null }), ...((trouble === 'stalled' || trouble === 'neverStarted') && { trouble }) };
}
