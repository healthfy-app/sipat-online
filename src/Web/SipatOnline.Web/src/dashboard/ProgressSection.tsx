import type { ReactNode } from 'react';
import type { LearningParticipantProgress } from '../api';
import { EmptyState } from '@/components/ui/page';
import type { TrainingOption } from '../trainings/useTrainingFilter';
import CompletionTimeline from './CompletionTimeline';
import DashboardPanel from './DashboardPanel';
import { pluralize } from './dashboardText';
import RecentActivity from './RecentActivity';
import { StepList, TrainingList } from './StepPanels';
import type { Step } from './whereAreThey';

/** Where people are (by day, or by training when several are on screen) and the pace over time. */
export default function ProgressSection({ participation, byTraining, trainings, trainingId, onOpenTraining, audienceOf, people, steps, selected, onSelectStep }: {
  participation: LearningParticipantProgress[]; byTraining: boolean; trainings: TrainingOption[]; trainingId: string | null;
  onOpenTraining: (id: string) => void; audienceOf: (id: string) => ReactNode; people: number; steps: Step[]; selected: string | null;
  onSelectStep: (key: string | null) => void;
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
          <StepList key={trainingId} onSelect={onSelectStep} selected={selected} steps={steps} />
        </DashboardPanel>
      )}

      <div className="grid min-w-0 content-start gap-4">
        <DashboardPanel count="Por data" id="completion-timeline-title" title="Ritmo de conclusão">
          <CompletionTimeline participation={participation} />
        </DashboardPanel>
        <DashboardPanel count="Últimos 14 dias" id="recent-activity-title" title="Engajamento">
          <RecentActivity participation={participation} />
        </DashboardPanel>
      </div>
    </section>
  );
}
