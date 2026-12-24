import type { CompanyRegistry, SipatEvent, SipatPlanSummary } from '@/api';
import { usePlan } from '@/plans/PlanContext';
import AudienceNames from '@/trainings/audience/AudienceNames';
import TrainingCard, { type Shut } from '@/trainings/card/TrainingCard';
import { periodLabel } from '@/trainings/trainingFormat';
import { cardActions, cardStats, coverAddress } from './sipatCardFacts';
import { phaseGroup, phaseLabel, preparing, sipatPhase } from '@/sipatBuilder/sipatPhase';
import type { SipatActions } from './useSipatActions';

/** The card of one training of the company, with what can be done with it where it stands. */
export default function SipatCard({ event, summary, registry, actions, basePath, operator, held, frozen, unitCount }: {
  event: SipatEvent; summary: SipatPlanSummary | undefined; registry: CompanyRegistry | null; actions: SipatActions; basePath: string; operator: boolean; held: boolean;
  /** What the end of the SIPAT froze on it. */
  frozen: ReadonlySet<Shut> | undefined;
  /** How many units who is looking reaches. */
  unitCount: number;
}) {
  const plan = usePlan();
  const current = sipatPhase(event, summary?.days ?? 0);
  const cancelled = event.status === 'Cancelled';
  // theirs to change; the others, for a coordinator, are the company's: only to be seen
  const theirs = summary?.own !== false;
  return (
    <TrainingCard
      // always said, the whole company too: one born for everyone by mistake shows right on its card
      audience={!theirs ? 'Da empresa' : summary && registry?.units.some(unit => unit.isActive) ? <AudienceNames registry={registry} targets={summary.targets ?? []} /> : null}
      busy={actions.working === event.id}
      cover={coverAddress(summary, operator)}
      ended={cancelled}
      live={current === 'published' || current === 'running'}
      duplicateLabel={theirs ? undefined : unitCount === 1 ? 'Fazer um igual para a minha unidade' : 'Fazer um igual para as minhas unidades'}
      {...cardActions(event, actions, { summary, stage: current })}
      onShut={() => plan.explain(plan.readOnly ? 'closed' : 'ended')}
      shut={frozen}
      openTo={`${basePath}/${event.id}`}
      period={periodLabel(event.startsAt, event.endsAt)}
      phase={held && phaseGroup(current) === 'draft' ? preparing : phaseLabel[current]}
      // the pencil opens the editor, to be tried; the others have nothing to show before the upgrade
      onLocked={held ? what => (what === 'edit' ? void actions.edit(event) : plan.ask(what)) : undefined}
      stats={cardStats(summary)}
      title={event.title}
    />
  );
}
