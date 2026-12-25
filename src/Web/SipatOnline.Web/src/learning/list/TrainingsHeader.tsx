import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';
import MyPhoto from '@/learning/MyPhoto';
import { ResumeCard } from './ResumeCard';
import { stage } from '@/learning/Stage';
import { TrainingFilters, type filters } from './TrainingFilters';
import type { getResumePoint, Training, TrainingState } from '@/learning/trainings';

/** The top of "Meus treinamentos": the greeting, the filter and, beside them, the badges and where the person stopped. */
export function TrainingsHeader({ participantName, participantId, isLoading, ready, offered, filter, onChoose, total, badges, hasExtras, resume, current }: {
  participantName?: string;
  participantId?: string;
  isLoading: boolean;
  ready: boolean;
  offered: ((typeof filters)[number] & { count: number })[];
  filter: TrainingState | null;
  onChoose: (state: TrainingState | null) => void;
  total: number;
  /** The place in the ranking and the prize draws. */
  badges: ReactNode;
  /** There is something to say beside the greeting. */
  hasExtras: boolean;
  resume: ReturnType<typeof getResumePoint>;
  current: Training | undefined;
}) {
  const firstName = participantName?.trim().split(' ')[0];
  return <header className={cn(stage, 'grid gap-6 rounded-[1.75rem] px-9 py-9 max-[640px]:rounded-[1.5rem] max-[640px]:px-5 max-[640px]:py-6',
    'min-[1000px]:grid-cols-[minmax(0,1fr)_auto] min-[1000px]:items-center')}>
    {/* the person's face beside the greeting; on a phone the counts go under both */}
    <div className={cn('grid min-w-0 content-center gap-x-6 gap-y-2 max-[640px]:gap-x-4', firstName && 'grid-cols-[auto_minmax(0,1fr)]')}>
      {firstName && <MyPhoto className="row-span-2 self-center max-[640px]:row-span-1" name={participantName ?? firstName} participantId={participantId} />}
      <div className="grid gap-1.5 self-end max-[640px]:gap-0.5 max-[640px]:self-center">
      {firstName && <p className="m-0 text-base font-semibold text-white/80">Olá, <span data-no-translate>{firstName}</span>.</p>}
      <h1 className="m-0 text-[clamp(2rem,3.4vw,3rem)] leading-[1.05] font-extrabold tracking-[-0.04em] text-white max-[640px]:text-[clamp(1.25rem,6.2vw,2rem)]">Meus treinamentos</h1>
      </div>
      {/* with all the trainings in the same state there is nothing to filter */}
      {ready && offered.length > 1 && <TrainingFilters filter={filter} offered={offered} onChoose={onChoose} total={total} />}
      {isLoading && <span aria-hidden="true" className="block h-6 w-56 animate-pulse max-[640px]:col-span-full max-[640px]:mt-2 rounded-full bg-white/10 motion-reduce:animate-none" />}
    </div>
    {hasExtras && <div className="grid justify-items-start gap-4 min-[1000px]:justify-items-end">
      {badges}
      {resume && current && <ResumeCard resume={resume} trainingTitle={current.title} />}
    </div>}
  </header>;
}
