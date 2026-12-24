import { courseLessons as titlesOf } from '@/courseEditor/courseTrack';
import { phaseGroup, phaseLabel, preparing as inPreparation, sipatPhase } from './sipatPhase';
import type { SipatBuilder } from './useSipatBuilder';

/** What the training, its board and who is on it say together, worked out again on every drawing. */
export function builderFacts({ canEditThemes, template, capabilities, mode, state, trainings }: SipatBuilder) {
  const { days, sipat, others, plans, stage, templateCourse } = state;
  const { held, tasting, fixed, watched } = mode;
  // the operation builds for any company; on Bronze (sipatonline.com.br/plans.html) the company only sees what it built
  const canCustomizeGrid = canEditThemes || tasting || capabilities?.customizeGrid !== false;
  const emptyDraft = fixed && !days.some(day => day.videos.some(Boolean));
  const sources = others.filter(item => item.id !== sipat?.id && (plans.find(plan => plan.sipatEventId === item.id)?.days ?? 0) > 0);
  // the operation's templates to start from, beside the company's own trainings
  const templateSources = trainings.filter(item => titlesOf(item).length > 0);
  const canCopy = sources.length > 0 || templateSources.length > 0;
  const phase = sipat ? sipatPhase(sipat, days.filter(day => day.videos.some(Boolean)).length) : null;
  const label = phase && (held && phaseGroup(phase) === 'draft' ? inPreparation : phaseLabel[phase]);
  // the name is edited in the title itself, whatever the training's status
  const canRename = tasting || (!held && !watched && stage === 'grid' && (!template || templateCourse !== null));
  return { canCustomizeGrid, emptyDraft, sources, templateSources, canCopy, label, canRename };
}

export type BuilderFacts = ReturnType<typeof builderFacts>;
