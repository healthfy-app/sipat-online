import type { ReactNode } from 'react';
import type { LearningParticipantProgress } from '../api';
import { EmptyState } from '@/components/ui/page';
import type { TrainingOption } from '../trainings/useTrainingFilter';
import CompletionTimeline from './CompletionTimeline';
import DashboardPanel from './DashboardPanel';
import { pluralize } from './dashboardText';
import RecentActivity from './RecentActivity';
import { StepList, TrainingList } from './StepPanels';
import type { Pace } from './pace';
import type { Step } from './whereAreThey';

/** Where people are (by day, or by training when several are on screen) and the pace over time. */
export default function ProgressSection({ participation, byTraining, trainings, trainingId, onOpenTraining, audienceOf, people, steps, pace, onOpen }: {
  participation: LearningParticipantProgress[]; byTraining: boolean; trainings: TrainingOption[]; trainingId: string | null;
  onOpenTraining: (id: string) => void; audienceOf: (id: string) => ReactNode; people: number; steps: readonly Step[]; pace: Pace;
  onOpen: (key: string) => void;
}) {
  return (
    <section aria-label="Progresso de todos os participantes" className="grid gap-4 lg:grid-cols-2">
      {participation.length === 0 ? (
        <DashboardPanel count="0 pessoas" id="where-they-are-title" title="Onde as pessoas estão">
          <EmptyState description="Quando um treinamento for publicado, aparece aqui em que dia cada pessoa está." title="Nenhum dia entregue" />
        </DashboardPanel>
      ) : byTraining ? (
        <DashboardPanel count={pluralize(trainings.length, 'treinamento', 'treinamentos')} id="by-training-title" title="Andamento por treinamento">
          <TrainingList audienceOf={audienceOf} onOpen={onOpenTraining} participation={participation} trainings={trainings} />
        </DashboardPanel>
      ) : (
        <DashboardPanel count={pluralize(people, 'pessoa', 'pessoas')} id="where-they-are-title" title="Onde as pessoas estão">
          <StepList key={trainingId} onOpen={onOpen} steps={steps} />
        </DashboardPanel>
      )}

      <div className="grid min-w-0 content-start gap-4">
        <DashboardPanel count="Por data" id="completion-timeline-title" title="Ritmo de conclusão">
          <CompletionTimeline onOpen={onOpen} people={pace.finished} series={pace.completions} />
        </DashboardPanel>
        <DashboardPanel count="Últimos 14 dias" id="recent-activity-title" title="Engajamento">
          <RecentActivity onOpen={onOpen} series={pace.visits} week={pace.lately} />
        </DashboardPanel>
      </div>
    </section>
  );
}
