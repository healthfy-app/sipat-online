import { Play } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { getCourseCover } from '@/courseCover';
import { cn } from '@/lib/utils';
import RankingBadge, { useRankingStanding } from '@/ranking/RankingBadge';
import MyDrawBadge from '@/draws/MyDrawBadge';
import { useMyDraws } from '@/draws/useMyDraws';
import { clearLinkedTraining, linkedTraining } from '@/trainings/trainingLink';
import { cascade } from '@/ui/motion';
import { useCoverArrival, useCoverTravel } from './coverTravel';
import { getOverallProgress, type LearningSummary } from './learningHelpers';
import LessonPicture from './LessonPicture';
import MyPhoto from './MyPhoto';
import { stage } from './Stage';
import TrainingBox from './TrainingBox';
import { findTraining, getPlayPath, getResumePoint, getTrainingPath, groupTrainings, playOnArrival, type TrainingState } from './trainings';
import { useLearningHome } from './useLearningHome';
import LearnerButton from './LearnerButton';
import { learningPage } from './pageStyles';

/** The filter of the boxes, by where the person is in each, with the color it has on them. */
const filters: { state: TrainingState; dot: string; text: string }[] = [
  { state: 'progress', dot: 'bg-signal', text: 'Em andamento' },
  { state: 'todo', dot: 'bg-white', text: 'Para fazer' },
  { state: 'soon', dot: 'bg-white/45', text: 'Em breve' },
  { state: 'done', dot: 'bg-mint', text: 'Concluídos' },
  { state: 'ended', dot: 'bg-white/45', text: 'Encerrados' },
];

/** How many boxes fit side by side, by how many there are and by the room there is for them. */
const columns = (count: number) => cn(
  count > 1 && '@min-[42rem]:grid-cols-2',
  count === 3 && '@min-[62rem]:grid-cols-3',
  count === 4 && '@min-[80rem]:grid-cols-4',
  count > 4 && '@min-[64rem]:grid-cols-3 @min-[88rem]:grid-cols-4',
);

/** "Meus treinamentos": every training of the participant in its box. A box opens the page of its training. */
export default function TrainingsPage({ participantName, participantId, setSummary }: {
  participantName?: string;
  /** Who is signed in: the home last seen is kept on the device under this person only. */
  participantId?: string;
  setSummary?: (summary: LearningSummary | null) => void;
}) {
  const { tracks, experiences, isLoading, isFresh, failure, retry } = useLearningHome(participantId);
  const trainings = useMemo(() => groupTrainings(tracks), [tracks]);
  const location = useLocation();
  const travel = useCoverTravel();
  useCoverArrival(!isLoading);

  // the training a link asked for, when this session started from one: straight to its page
  const [linked] = useState(() => linkedTraining());
  const linkedTo = linked ? findTraining(linked, trainings) : undefined;
  // it is for a training this person does not have (ended, cancelled, another company's): said once
  const unavailable = (!!linked && isFresh && !linkedTo) || !!(location.state as { unavailable?: boolean } | null)?.unavailable;
  useEffect(() => { if (linked && (linkedTo || isFresh)) clearLinkedTraining(); }, [linked, linkedTo, isFresh]);

  // with the boxes on the screen already, a failed refresh stays quiet
  const error = trainings.length === 0 && !isFresh ? failure : '';
  const ready = !isLoading && !error;
  const percentage = getOverallProgress(tracks);
  const done = trainings.filter(training => training.state === 'done').length;
  useEffect(() => {
    setSummary?.(ready && trainings.length > 0 ? { percentage, completed: done, total: trainings.length, word: 'treinamento' } : null);
  }, [setSummary, ready, percentage, done, trainings.length]);
  useEffect(() => () => setSummary?.(null), [setSummary]);

  const standing = useRankingStanding(participantId, ready && trainings.length > 0);
  const draws = useMyDraws(participantId, ready && trainings.length > 0);
  const firstName = participantName?.trim().split(' ')[0];
  // what is on the way is one tap from the video where it stopped, without going through its page (while there is one
  // to watch: in a training that waits for its next day there is not)
  const current = trainings.find(training => training.state === 'progress' && !training.waiting);
  const resume = current ? getResumePoint(current, tracks, experiences) : null;
  const [chosen, setChosen] = useState<TrainingState | null>(null);
  const offered = filters.map(item => ({ ...item, count: trainings.filter(training => training.state === item.state).length })).filter(item => item.count > 0);
  // what was chosen may be gone (the last one to do was finished): then all show again
  const filter = offered.length > 1 && offered.some(item => item.state === chosen) ? chosen : null;
  const listed = filter ? trainings.filter(training => training.state === filter) : trainings;
  const badge = <div className="flex flex-wrap gap-3 min-[1000px]:justify-end">
    <RankingBadge gold={done > 0 && done === trainings.length} standing={standing} />
    <MyDrawBadge draws={draws} />
  </div>;

  if (linkedTo) return <Navigate replace to={getTrainingPath(linkedTo, trainings)} />;

  return <main className={learningPage}>
    {unavailable && <p className="m-0 mb-4 rounded-xl bg-white px-4 py-3 text-[0.9375rem] font-semibold text-ink-soft" role="status">
      Este treinamento não está disponível para você. Aqui estão os seus treinamentos.
    </p>}

    <header className={cn(stage, 'grid gap-6 rounded-[1.75rem] px-9 py-9 max-[640px]:rounded-[1.5rem] max-[640px]:px-5 max-[640px]:py-6',
      'min-[1000px]:grid-cols-[minmax(0,1fr)_auto] min-[1000px]:items-center')}>
      {/* the person's face beside the greeting; on a phone the counts go under both */}
      <div className={cn('grid min-w-0 content-center gap-x-6 gap-y-2 max-[640px]:gap-x-4', firstName && 'grid-cols-[auto_minmax(0,1fr)]')}>
        {firstName && <MyPhoto className="row-span-2 self-center max-[640px]:row-span-1" name={participantName ?? firstName} participantId={participantId} />}
        <div className="grid gap-1.5 self-end max-[640px]:gap-0.5 max-[640px]:self-center">
        {firstName && <p className="m-0 text-base font-semibold text-white/80">Olá, <span data-no-translate>{firstName}</span>.</p>}
        <h1 className="m-0 text-[clamp(2rem,3.4vw,3rem)] leading-[1.05] font-extrabold tracking-[-0.04em] text-white max-[640px]:text-[clamp(1.25rem,6.2vw,2rem)]">Meus treinamentos</h1>
        </div>
        {/* only the states the person has; with all the trainings in the same one there is nothing to filter. On a phone they slide */}
        {ready && offered.length > 1 && <div aria-label="Filtrar os treinamentos" className="-mx-1 flex gap-2 overflow-x-auto p-1 [scrollbar-width:none] max-[640px]:col-span-full max-[640px]:mt-1" role="group">
          {[{ state: null, dot: null, text: 'Todos', count: trainings.length }, ...offered].map(({ state, dot, text, count }) => <button aria-pressed={filter === state}
            className={cn('inline-flex min-h-10! shrink-0 cursor-pointer items-center gap-2 rounded-full border-0 px-3.5 text-[0.875rem]! leading-none! font-bold! whitespace-nowrap tabular-nums',
              'transition-[background-color,scale] duration-200 ease-out active:scale-[0.97] focus-visible:outline-3! focus-visible:outline-offset-1! focus-visible:outline-signal!',
              filter === state ? 'bg-white text-(--rank-ink,var(--color-forest-deep))' : 'bg-white/10 text-white hover:bg-white/18')}
            key={text} onClick={() => setChosen(state)} type="button">
            {dot && <span aria-hidden="true" className={cn('size-2 rounded-full', filter === state && state !== 'progress' ? 'bg-action' : dot)} />}
            {text} <span className={filter === state ? 'text-ink-soft' : 'text-white/70'}>{count}</span>
          </button>)}
        </div>}
        {isLoading && <span aria-hidden="true" className="block h-6 w-56 animate-pulse max-[640px]:col-span-full max-[640px]:mt-2 rounded-full bg-white/10 motion-reduce:animate-none" />}
      </div>
      {(standing || resume || draws.length > 0) && <div className="grid justify-items-start gap-4 min-[1000px]:justify-items-end">
        {badge}
        {resume && current && <Link className={cn('group grid w-full max-w-[26rem] grid-cols-[auto_minmax(0,1fr)] items-center gap-3.5 rounded-[1.25rem] bg-white/8 p-2.5 pr-4 min-[480px]:grid-cols-[auto_minmax(0,1fr)_auto] text-white no-underline',
          'shadow-[inset_0_0_0_1px_rgb(255_255_255/14%)] transition-[background-color,scale] duration-200 ease-out hover:bg-white/14 active:scale-[0.98] focus-visible:outline-3! focus-visible:outline-offset-2! focus-visible:outline-signal!')}
          state={playOnArrival} to={resume.path}>
          <span className="relative block aspect-video w-28 overflow-hidden rounded-xl bg-forest-deep max-[400px]:w-24">
            <LessonPicture className="block size-full object-cover" cover={resume.track.coverUrl ?? getCourseCover(resume.track.title)} eager lesson={resume.lesson} />
            {/* on a narrow phone the mark to play is on the picture, and the words take the room */}
            <span aria-hidden="true" className="absolute top-1/2 left-1/2 grid size-8 -translate-1/2 place-items-center rounded-full bg-signal text-forest-deep min-[480px]:hidden">
              <Play className="ml-0.5 size-3.5" fill="currentColor" strokeWidth={0} />
            </span>
            <span aria-hidden="true" className="absolute inset-x-0 bottom-0 h-1 bg-white/30"><span className="block h-full bg-signal" style={{ width: `${resume.lesson.watchedPercentage}%` }} /></span>
          </span>
          <span className="grid gap-0.5">
            <span className="text-[0.8125rem] leading-tight font-extrabold text-signal">Continue de onde parou</span>
            <strong className="truncate text-[0.9375rem] leading-snug font-bold" data-no-translate>{resume.lesson.title}</strong>
            <span className="truncate text-[0.8125rem] leading-tight font-semibold text-white/75" data-no-translate>{current.title}</span>
          </span>
          <span aria-hidden="true" className="hidden size-10 place-items-center rounded-full bg-signal text-forest-deep transition-[scale] duration-200 ease-out min-[480px]:grid motion-safe:group-hover:scale-108">
            <Play className="ml-0.5 size-[1.125rem]" fill="currentColor" strokeWidth={0} />
          </span>
        </Link>}
      </div>}
    </header>

    <div className="@container mt-7 max-[640px]:mt-5">
      {isLoading && <div aria-busy="true" className="grid gap-6 @min-[42rem]:grid-cols-2 @min-[62rem]:grid-cols-3" role="status">
        <span className="sr-only">Carregando os seus treinamentos...</span>
        {[0, 1, 2].map(item => <div aria-hidden="true" className="overflow-hidden rounded-[1.5rem] bg-white shadow-[0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)] nth-[n+2]:max-[640px]:hidden" key={item}>
          <div className="aspect-video animate-pulse bg-moss-85 motion-reduce:animate-none" />
          <div className="grid gap-3 px-5 pt-6 pb-8">
            <div className="h-6 w-3/5 animate-pulse rounded-lg bg-mist-62 motion-reduce:animate-none" />
            <div className="h-4 w-2/5 animate-pulse rounded-lg bg-mist-62 motion-reduce:animate-none" />
            <div className="mt-4 h-11 w-32 animate-pulse rounded-full bg-mist-62 motion-reduce:animate-none" />
          </div>
        </div>)}
      </div>}

      {error && <div className="grid justify-items-center gap-4 rounded-[1.5rem] bg-white px-6 py-12 text-center shadow-[0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)]" role="alert">
        <p className="m-0 text-base font-semibold text-forest">{error}</p>
        <LearnerButton onClick={retry} variant="primary">Tentar novamente</LearnerButton>
      </div>}

      {ready && trainings.length === 0 && <section className="grid justify-items-center gap-2 rounded-[1.5rem] bg-white px-6 py-14 text-center shadow-[0_22px_44px_-26px_--alpha(var(--color-forest-deep)/45%)]">
        <span aria-hidden="true" className="mb-2 grid size-16 place-items-center rounded-full bg-action-soft text-action-deep"><Play className="ml-1 size-6" fill="currentColor" strokeWidth={0} /></span>
        <h2 className="m-0 text-[1.375rem] leading-tight font-extrabold tracking-[-0.02em] text-balance text-forest">Você ainda não tem um treinamento disponível</h2>
        <p className="m-0 max-w-[34rem] text-base leading-normal font-medium text-ink-soft">Sua empresa ainda não abriu o próximo treinamento. Assim que ele começar, ele aparece aqui. É só voltar a esta página.</p>
      </section>}

      {ready && trainings.length > 0 && <ul aria-label="Seus treinamentos" className={cn('m-0 grid list-none gap-6 p-0', columns(trainings.length), cascade)} key={filter ?? 'all'}>
        {listed.map((training, index) => <li className={cn('min-w-0', trainings.length === 1 && 'mx-auto w-full max-w-[72rem]')} key={training.id}>
          <TrainingBox alone={trainings.length === 1} draw={draws.some(draw => draw.sipatEventId === training.id)} eager={index < 4} onOpen={event => travel(event, training.id)} playTo={getPlayPath(training, tracks, experiences)}
            to={getTrainingPath(training, trainings)} training={training} />
        </li>)}
      </ul>}
    </div>
  </main>;
}
