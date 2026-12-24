import { Page } from '@/components/ui/page';
import { cn } from '@/lib/utils';
import BuilderGridStage from './board/BuilderGridStage';
import BuilderHero from './hero/BuilderHero';
import BuilderMessages from './BuilderMessages';
import BuilderSetupStage from './BuilderSetupStage';
import BuilderUnavailable from './BuilderUnavailable';
import BuilderWindows from './BuilderWindows';
import { builderFacts } from './builderFacts';
import { useSipatBuilder } from './useSipatBuilder';

/**
 * One SIPAT of a company: a week of training. It is built as a draft (start date, days, a theme for each day),
 * can start from another SIPAT, and goes live when published. The company's administrator and the operator use it alike,
 * except on Bronze: there only the operator builds, and the company sees the grid, of its trainings and of the ready ones.
 * A coordinator builds what is only of their units, the same way; the company's that also reaches them opens to be seen.
 */
export default function SipatBuilderPage({ basePath, canEditThemes = false, template = false }: {
  basePath: string; canEditThemes?: boolean;
  /** A template of the operation (the route's `courseId`): the same board, of no company, so without dates, audience, link or publishing. */
  template?: boolean;
}) {
  const builder = useSipatBuilder({ basePath, canEditThemes, template });
  const { state, mode, catalog, load, unitScope, readyId, ready, adrift, looking, actions, issues, issueCount, leaveTaste } = builder;
  const { loading, error, missing, stage, showIssues } = state;

  if (loading || adrift || looking || !catalog || missing || (readyId && !ready)) {
    return <BuilderUnavailable basePath={basePath} error={error} mine={unitScope.mine} missing={missing} noCatalog={!catalog} onRetry={() => void load()} waiting={loading || adrift || looking} />;
  }

  const facts = builderFacts(builder);
  return <Page className={cn('min-[761px]:-mb-6 short:-mt-5 short:-mb-9 short:gap-2.5', stage === 'grid' && 'min-[761px]:flex min-[761px]:min-h-[calc(100dvh-3.5rem)] min-[761px]:flex-col short:min-h-[calc(100dvh-1.5rem)]')}>
    <BuilderHero builder={builder} catalog={catalog} facts={facts} />

    <input accept="image/png,image/jpeg,image/webp" aria-label="Capa do treinamento" className="sr-only" onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) void actions.changeCover(file); }} ref={actions.coverPicker} tabIndex={-1} type="file" />
    <BuilderMessages basePath={basePath} emptyDraft={facts.emptyDraft} error={error} issues={showIssues && issueCount > 0 && stage === 'grid' ? issues : null} mode={mode}
      noSubjects={catalog.subjects.length === 0} onLeaveTaste={leaveTaste} />

    {stage === 'setup'
      ? <BuilderSetupStage builder={builder} canCopy={facts.canCopy} />
      : !facts.emptyDraft && <BuilderGridStage builder={builder} catalog={catalog} facts={facts} />}

    <BuilderWindows builder={builder} catalog={catalog} facts={facts} />
  </Page>;
}
