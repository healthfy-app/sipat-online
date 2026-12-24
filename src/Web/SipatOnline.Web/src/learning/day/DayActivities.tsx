import type { ReactNode } from 'react';
import CourseDialog from '@/components/CourseDialog';
import { cn } from '@/lib/utils';

/** The white box under the video that holds the games of the day, and its failure. */
export const lessonDetails = 'overflow-hidden rounded-[16px] border border-solid border-edge bg-white';
const card = 'flex min-h-[5.5rem] w-full min-w-0 cursor-pointer items-center justify-between gap-[0.75rem] rounded-[12px] border border-solid border-edge-strong bg-paper p-[1rem] text-left text-[0.85rem] text-forest transition-[border-color,box-shadow,transform] duration-140 ease-[ease] hover:border-action hover:bg-white hover:shadow-[0_3px_12px_--alpha(var(--color-forest)/9%)] hover:[transform:translateY(-1px)] focus-visible:outline-2 focus-visible:outline-offset-[3px] focus-visible:outline-action focus-visible:outline-solid';
const badge = 'inline-grid min-h-[1.5rem] shrink-0 place-items-center rounded-full bg-paper px-[0.55rem] py-0 text-[0.72rem] font-extrabold text-ink-soft';

/** One game of the day, as the participant sees it in the list: done, skipped, or still to play. */
export interface DayActivity { id: string; title: string; outcome: 'completed' | 'skipped' | null }

/**
 * "Atividades para praticar": the day's games and the list that starts one. The page decides what starting does
 * (and pauses the video while the list is open); the game being played comes in as `children`.
 */
export default function DayActivities({ activities, listOpen, notice, onOpenList, onCloseList, onStart, children }: {
  activities: DayActivity[];
  listOpen: boolean;
  notice?: string;
  onOpenList: () => void;
  onCloseList: () => void;
  onStart: (activityId: string) => void;
  children?: ReactNode;
}) {
  if (!activities.length) return null;
  return <section aria-labelledby="learning-activities-title" className={cn(lessonDetails, 'grid gap-[0.6rem] px-[1rem] py-[0.9rem]')}>
    <div className="grid gap-[0.25rem]">
      <div className="flex items-center justify-between gap-[0.75rem]">
        <h2 className="m-0 text-[0.9rem] text-forest" id="learning-activities-title">Atividades para praticar</h2>
        <span className="grid min-h-[1.5rem] min-w-[1.5rem] place-items-center rounded-full bg-paper px-[0.35rem] py-0 text-[0.7rem] font-extrabold text-ink-soft">{activities.length}</span>
      </div>
      <p className="m-0 text-[0.76rem] leading-[1.4] text-ink-soft">Jogos opcionais para praticar. Pular não bloqueia a conclusão do treinamento.</p>
    </div>
    {/* the "!" beats the participant's "font: inherit" on every button */}
    <button aria-expanded={listOpen} aria-haspopup="dialog" className="flex w-full cursor-pointer items-center justify-between gap-[0.75rem] rounded-[10px] border border-solid border-edge-strong bg-paper px-[0.65rem] py-[0.45rem] text-left text-[0.78rem]! font-extrabold! text-forest hover:border-action hover:bg-action-soft"
      onClick={onOpenList} type="button">
      Ver atividades <span aria-hidden="true">→</span>
    </button>
    {notice && <p role="status">{notice}</p>}
    {listOpen && (
      <CourseDialog learner onClose={onCloseList} title="Atividades para praticar" wide>
        <p className="m-0 mb-[1.25rem] max-w-[40rem] text-[0.83rem] leading-[1.55] text-ink-soft">Escolha uma atividade para revisar o conteúdo. Todas são opcionais e não bloqueiam seu progresso.</p>
        <div className="grid auto-rows-[1fr] grid-cols-[repeat(auto-fit,minmax(min(100%,14rem),1fr))] gap-[0.625rem]">
          {activities.map(activity => {
            const status = activity.outcome === 'completed'
              ? 'Concluída'
              : activity.outcome === 'skipped'
                ? 'Pulada'
                : 'Iniciar atividade';
            return (
              <button
                aria-label={`${activity.title} · ${status}`}
                className={card}
                key={activity.id}
                onClick={() => onStart(activity.id)}
                type="button"
              >
                <span className="leading-[1.45] font-bold wrap-anywhere" data-no-translate>{activity.title}</span>
                <span aria-hidden="true" className={cn(badge, activity.outcome === 'completed' && 'size-[1.5rem] bg-action-soft p-0 text-action-deep', !activity.outcome && 'size-[1.5rem] bg-action-soft p-0 text-action')}>
                  {activity.outcome === 'completed' ? '✓' : activity.outcome === 'skipped' ? 'Pulada' : '→'}
                </span>
              </button>
            );
          })}
        </div>
      </CourseDialog>
    )}
    {children}
  </section>;
}
