import { Check, ChevronRight, CircleDashed, CirclePlay, Gamepad2, SkipForward, type LucideIcon } from 'lucide-react';
import { useId, useState, type ReactNode } from 'react';
import type { LearningLessonProgress, OutcomeGame } from '@/api';
import { Expand } from '@/components/ui/expand';
import { formatDuration } from '@/dashboard/companyDashboardData';
import { brasiliaMoment, brasiliaShortDay, plural } from '@/lib/format';
import { cn } from '@/lib/utils';
import { dayAndMonth } from '@/trainings/dayOpening';
import { doneOn, hasBegun, isDone, type PersonDay } from './personDays';

/** How a day went, in a few words. */
function howItWent(day: PersonDay): string {
  const { card } = day;
  if (card.isLocked) return card.opensOn ? `Abre em ${dayAndMonth(card.opensOn)}` : 'Ainda não abriu';
  const done = doneOn(day);
  if (done) return `Concluído em ${brasiliaShortDay(done)}`;
  if (isDone(day)) return 'Concluído';
  return hasBegun(day) ? `${card.completedLessonCount} de ${plural(card.lessonCount, 'vídeo', 'vídeos')}` : 'Não começou';
}

function Line({ icon: Icon, done = false, title, children }: { icon: LucideIcon; done?: boolean; title: ReactNode; children: ReactNode }) {
  return (
    <li className="flex items-start gap-2.5 py-1.5">
      <Icon aria-hidden="true" className={cn('mt-0.5 size-4 shrink-0', done ? 'text-primary' : 'text-muted-foreground')} />
      <span className="flex min-w-0 flex-1 flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5">
        <span className="min-w-0 [overflow-wrap:anywhere]">{title}</span>
        <span className="text-xs text-muted-foreground tabular-nums">{children}</span>
      </span>
    </li>
  );
}

function VideoLine({ video }: { video: LearningLessonProgress }) {
  const begun = video.watchedPercentage > 0;
  return (
    <Line done={video.isCompleted} icon={video.isCompleted ? Check : begun ? CirclePlay : CircleDashed} title={<span data-no-translate>{video.title}</span>}>
      {video.isCompleted ? (video.completedAt ? `Concluído em ${brasiliaMoment(video.completedAt)}` : 'Concluído')
        : begun ? `${video.watchedPercentage}% · ${formatDuration(video.watchedMilliseconds ?? 0)}` : 'Não iniciado'}
    </Line>
  );
}

/** One game and what the person made of it. */
export function GameLine({ game }: { game: OutcomeGame }) {
  const played = game.outcome === 'completed';
  return (
    <Line done={played} icon={played ? Gamepad2 : SkipForward} title={game.title ? <span data-no-translate>{game.title}</span> : 'Jogo que saiu da biblioteca'}>
      {played ? 'Concluído' : 'Pulado'}
      {played && game.stars > 0 && <> · <span>{plural(game.stars, 'estrela', 'estrelas')}</span></>}
      {played && game.score > 0 && <> · <span>{plural(game.score, 'ponto', 'pontos')}</span></>}
    </Line>
  );
}

/** A day of the person: how it went and, once opened, each of its videos and games. */
export function PersonDayRow({ day, startOpen }: { day: PersonDay; startOpen: boolean }) {
  const [open, setOpen] = useState(startOpen);
  const inside = useId();
  const empty = day.videos.length + day.games.length === 0;
  return (
    <li className="border-b border-border last:border-0">
      <button
        aria-controls={inside}
        aria-expanded={open}
        className="m-0 flex min-h-11 w-full cursor-pointer items-center gap-2 border-0 bg-transparent px-0 py-2 text-left text-sm text-foreground hover:bg-muted/50 focus-visible:outline-2 focus-visible:outline-offset-[-2px] focus-visible:outline-ring disabled:cursor-default disabled:hover:bg-transparent"
        disabled={empty}
        onClick={() => setOpen(!open)}
        type="button"
      >
        <ChevronRight aria-hidden="true" className={cn('size-4 shrink-0 text-muted-foreground transition-transform', open && 'rotate-90', empty && 'invisible')} />
        <span className="flex min-w-0 flex-1 flex-wrap items-baseline justify-between gap-x-3 gap-y-0.5">
          <span className="min-w-0 [overflow-wrap:anywhere]">
            {day.number && <strong className="font-semibold">{day.number}</strong>}
            {day.number && day.title && ' · '}
            {day.title && <span className={cn(!day.number && 'font-semibold')} data-no-translate>{day.title}</span>}
          </span>
          <span className={cn('text-xs tabular-nums', isDone(day) ? 'font-semibold text-primary' : 'text-muted-foreground')}>{howItWent(day)}</span>
        </span>
      </button>
      <Expand id={inside} open={open}>
        <ul className="m-0 mb-2 grid list-none gap-0 p-0 pl-6 text-sm">
          {day.videos.map(video => <VideoLine key={video.id} video={video} />)}
          {day.games.map(game => <GameLine game={game} key={`${game.recordedAt}-${game.title}`} />)}
        </ul>
      </Expand>
    </li>
  );
}
