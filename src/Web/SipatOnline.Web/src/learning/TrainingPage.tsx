import { ArrowLeft, ArrowRight, CalendarDays, Film, Lock, Play } from 'lucide-react';
import { useEffect, useMemo, useState, type ReactNode } from 'react';
import { Link, Navigate } from 'react-router-dom';
import { getAssignedLearningTrack, type LearningExperience, type LearningTrackCard } from '@/api';
import { getCourseCover } from '@/courseCover';
import { cn } from '@/lib/utils';
import RankingBadge, { useRankingStanding } from '@/ranking/RankingBadge';
import MyDrawBadge from '@/draws/MyDrawBadge';
import { useMyDraws } from '@/draws/useMyDraws';
import { coverOf, useCoverArrival, useCoverTravel } from './coverTravel';
import {
  formatDuration,
  getLearningErrorMessage,
  getMotivation,
  getNextLesson,
  getRemainingCourseMinutes,
  getResumeLesson,
  getTrackDisplayTitle,
  getTrackPath,
  getTrackProgress,
  groupTracksByDay,
  isClosed,
  opensLine,
  type LearningSummary,
} from './learningHelpers';
import LessonPicture from './LessonPicture';
import ProgressBar from './ProgressBar';
import { stage } from './Stage';
import { StatePill } from './TrainingBox';
import TrainingCover from './TrainingCover';
import { countOf, findTraining, groupTrainings, type Training } from './trainings';
import { useLearningHome } from './useLearningHome';
import WeekVideos from './WeekVideos';
import LearnerButton from './LearnerButton';
import { errorPanel, errorText, learningPage } from './pageStyles';

/** The trophy of the first three of the ranking: gold is the yellow of the ranking badge. */
const podiumColor = { 1: 'text-signal', 2: 'text-steel-103', 3: 'text-copper-280' } as const;

const readSession = (key: string) => { try { return sessionStorage.getItem(key); } catch { return null; } };
const writeSession = (key: string) => { try { sessionStorage.setItem(key, 'shown'); } catch { /* private mode: it is simply said again */ } };

/** The page of one training: what it is and how far the person is, on the green stage, and its days with their videos. */
export default function TrainingPage({ trainingId, participantId, setSummary }: {
  /** Its name in the address, or its id. */
  trainingId: string;
  /** Who is signed in: the home last seen is kept on the device under this person only. */
  participantId?: string;
  setSummary?: (summary: LearningSummary | null) => void;
}) {
  const { tracks: allTracks, experiences, isFresh, failure, retry } = useLearningHome(participantId);
  const training = useMemo(() => findTraining(trainingId, groupTrainings(allTracks)), [trainingId, allTracks]);
  const travel = useCoverTravel();
  useCoverArrival(!!training);

  useEffect(() => {
    setSummary?.(training ? { percentage: training.percentage, completed: training.partsDone, total: training.parts, word: training.word } : null);
  }, [setSummary, training]);
  useEffect(() => () => setSummary?.(null), [setSummary]);

  const standing = useRankingStanding(participantId, !!training);

  // each day with its videos, as they came with the home
  const known = useMemo(() => Object.fromEntries(Object.entries(experiences).map(([id, experience]) => [id, experience.lessons])), [experiences]);
  const milestone = useMilestone(training);

  // not a training of this person (ended by the company, another company's, an old address): theirs are one page back
  if (!training && isFresh) return <Navigate replace state={{ unavailable: allTracks.length > 0 }} to="/learning" />;

  // a training delivered before the days existed has parts without a day: each part is shown as one block, in the
  // same layout as the days of the others
  const days = !training ? [] : groupTracksByDay(training.tracks, training.tracks) ?? training.tracks.map((track, index) => ({
    key: `part|${track.id}`, position: index + 1, title: getTrackDisplayTitle(track.title), tracks: [track],
    completed: getTrackProgress(track) === 100 ? 1 : 0, total: 1, percentage: getTrackProgress(track),
  }));

  return <main className={learningPage}>
    {/* the first visit on a device: the shape of the page while the answer comes */}
    {!training && !failure && <div aria-busy="true" className="grid gap-6" role="status">
      <span className="sr-only">Carregando o seu treinamento...</span>
      <div aria-hidden="true" className={cn(stage, 'grid content-start gap-5 rounded-[1.75rem] p-8 max-[800px]:p-5')}>
        <div className="h-10 w-48 animate-pulse rounded-full bg-white/10 motion-reduce:animate-none" />
        <div className="flex items-center gap-5">
          <div className="aspect-video w-52 animate-pulse rounded-2xl bg-white/10 motion-reduce:animate-none max-[800px]:w-28" />
          <div className="grid flex-1 gap-3">
            <div className="h-9 w-3/5 animate-pulse rounded-lg bg-white/10 motion-reduce:animate-none" />
            <div className="h-5 w-2/5 animate-pulse rounded-lg bg-white/10 motion-reduce:animate-none" />
          </div>
        </div>
        <div className="h-24 w-full max-w-[34rem] animate-pulse rounded-2xl bg-white/10 motion-reduce:animate-none" />
      </div>
      <div aria-hidden="true" className="grid gap-4 rounded-[1.25rem] border border-edge bg-white p-5">
        <div className="h-10 w-2/3 animate-pulse rounded-lg bg-mist-71 motion-reduce:animate-none" />
        <div className="grid grid-cols-5 gap-3 max-[1100px]:grid-cols-2">
          {[0, 1, 2, 3, 4].map(item => <div className="aspect-[4/3] animate-pulse rounded-xl bg-mist-71 motion-reduce:animate-none max-[1100px]:nth-[n+3]:hidden" key={item} />)}
        </div>
      </div>
    </div>}

    {!training && failure && <div className={errorPanel} role="alert">
      <p className={errorText}>{failure}</p>
      <LearnerButton onClick={retry}>Tentar novamente</LearnerButton>
    </div>}

    {training && <>
      <Hero back={<Link className={cn('inline-flex min-h-11 w-fit items-center gap-2 rounded-full bg-white/10 pr-4.5 pl-3.5 text-[0.9375rem] font-bold text-white no-underline shadow-[inset_0_0_0_1px_rgb(255_255_255/14%)]',
        'transition-[background-color,scale] duration-200 ease-out hover:bg-white/18 active:scale-[0.97] focus-visible:outline-3! focus-visible:outline-offset-2! focus-visible:outline-signal!')}
        onClick={event => travel(event, training.id)} to="/learning"><ArrowLeft aria-hidden="true" className="size-[1.125rem]" strokeWidth={2.5} /> Meus treinamentos</Link>}
        allTracks={allTracks} experiences={experiences} participantId={participantId} standing={standing} training={training} />

      {milestone !== null && <p className="m-0 mb-[1.25rem] rounded-[10px] border border-solid border-edge-strong bg-doing-soft px-[1rem] py-[0.9rem] font-bold text-doing" role="status">{milestone}</p>}

      {/* one per training: another training opens with its own days closed, the first one open */}
      {days.length > 0 && <WeekVideos allTracks={allTracks} days={days} key={training.id}
        known={Object.keys(known).length > 0 ? known : undefined} />}
    </>}
  </main>;
}

/** Said once in the session, on reaching a quarter and half of a training. */
function useMilestone(training: Training | undefined): string | null {
  const [shown, setShown] = useState<number | null>(null);
  const reached = !training || training.percentage >= 100 ? null : training.percentage >= 50 ? 50 : training.percentage >= 25 ? 25 : null;
  const id = training?.id;
  useEffect(() => {
    if (reached === null || !id) return;
    const key = `sipat-learning-milestone:${id}:${reached}`;
    if (readSession(key)) return;
    writeSession(key);
    setShown(reached);
  }, [reached, id]);
  if (shown === null || !training) return null;
  if (shown === 50) return 'Você chegou à metade do treinamento. Continue no seu ritmo.';
  return training.partsDone > 0
    ? `Você concluiu ${countOf(training.partsDone, training.word)}. Falta pouco para a metade do treinamento.`
    : 'Você já avançou no treinamento. Continue no seu ritmo.';
}

function Hero({ training, allTracks, experiences, participantId, standing, back }: {
  training: Training;
  allTracks: LearningTrackCard[];
  experiences: Readonly<Record<string, LearningExperience>>;
  participantId?: string;
  standing: ReturnType<typeof useRankingStanding>;
  back: ReactNode;
}) {
  const { tracks, percentage, state, word, waiting } = training;
  const isComplete = state === 'done';
  // the day in the middle of which the person is; else the next one with something to watch
  const open = tracks.filter(track => !isClosed(track));
  const resumeTrack = open.find(track => getTrackProgress(track) > 0 && getTrackProgress(track) < 100) ?? null;
  const nextTrack = isComplete ? null : resumeTrack ?? open.find(track => getTrackProgress(track) < 100) ?? null;
  const { experience, problem } = useDay(nextTrack?.id ?? null, experiences);
  const lesson = experience ? (resumeTrack ? getResumeLesson(experience.lessons) : getNextLesson(experience.lessons)) : null;
  const resuming = !!resumeTrack && !!lesson;
  const minutesLeft = resuming && experience ? getRemainingCourseMinutes(experience.lessons, lesson) : null;
  const path = nextTrack ? `${getTrackPath(nextTrack, allTracks)}${resuming ? `?lesson=${encodeURIComponent(lesson.id)}` : ''}` : '';
  const started = percentage > 0 || tracks.some(track => getTrackProgress(track) > 0);
  const subject = nextTrack ? getTrackDisplayTitle(nextTrack.title) : '';
  const place = standing?.position;
  const podium = place === 1 || place === 2 || place === 3 ? place : null;
  const draws = useMyDraws(participantId);

  return <section aria-labelledby="training-title" className={cn(stage,
    'mb-7 grid gap-x-8 gap-y-6 rounded-[1.75rem] p-7 max-[800px]:rounded-[1.5rem] max-[800px]:p-5',
    nextTrack ? 'min-[801px]:grid-cols-[minmax(0,1fr)_minmax(14rem,19rem)]' : 'min-[801px]:grid-cols-[minmax(0,1fr)_auto]')}>
    <div className="grid min-w-0 content-start justify-items-start gap-4">
      {back}

      {/* on a phone the name has the whole width, under the cover */}
      <div className="flex min-w-0 items-center gap-6 max-[1100px]:gap-5 max-[560px]:grid max-[560px]:w-full max-[560px]:grid-cols-[auto_minmax(0,1fr)] max-[560px]:gap-x-3.5 max-[560px]:gap-y-3">
        <span className="block aspect-video w-44 shrink-0 overflow-hidden rounded-2xl bg-forest shadow-[0_18px_36px_-16px_rgb(0_0_0/70%),0_0_0_1px_rgb(255_255_255/14%)] max-[1100px]:w-40 max-[560px]:w-28 max-[560px]:rounded-xl"
          data-cover={training.id} style={coverOf(training.id)}>
          <TrainingCover cover={training.cover} eager id={training.id} title={training.title} />
        </span>
        <div className="grid min-w-0 gap-2 max-[560px]:contents">
          <StatePill state={state} />
          <h1 className={cn('m-0 font-extrabold tracking-[-0.035em] text-balance text-white wrap-anywhere max-[560px]:col-span-2',
            training.title.length > 60 ? 'text-[clamp(1.25rem,2vw,1.75rem)] leading-[1.2]' : 'text-[clamp(1.5rem,2.5vw,2.125rem)] leading-[1.1]')} data-no-translate id="training-title">{training.title}</h1>
          <Facts className="max-[560px]:col-span-2 max-[560px]:-mt-1" training={training} />
        </div>
      </div>

      {/* the place in the games ranking, on a narrow screen: under the name (a wide one has it on the right, see below) */}
      <RankingBadge className="min-[801px]:hidden" gold={isComplete} standing={standing} />
      {/* the prize draw at the end of this training, where the company has one: what the days lead to */}
      <MyDrawBadge draws={draws} sipatEventId={training.id} />

      {isComplete && <div className="grid gap-1">
        <p className="m-0 text-[1.25rem] leading-tight font-extrabold tracking-[-0.015em] text-mint">Treinamento concluído. Parabéns!</p>
        <p className="m-0 text-base leading-normal font-medium text-white/80">Você assistiu a todos os vídeos. <Link className="font-bold text-white underline decoration-signal decoration-2 underline-offset-4" to="/learning/certificates">Ver meu certificado</Link></p>
      </div>}

      <div className={cn('grid w-full max-w-[34rem] gap-2', isComplete && 'rounded-2xl bg-mint/10 px-4 py-3.5')}>
        <div className="flex flex-wrap justify-between gap-x-4 gap-y-1 text-[0.875rem] leading-snug font-semibold tabular-nums">
          <span>{training.partsDone} de {countOf(training.parts, word)} {training.parts === 1 ? 'concluído' : 'concluídos'}</span>
          <strong className={cn('font-extrabold', isComplete ? 'text-mint' : 'text-signal')}>{percentage}%<span className="max-[460px]:hidden"> do treinamento</span></strong>
        </div>
        <ProgressBar barClassName={cn('rounded-full', isComplete ? 'bg-mint' : 'bg-signal')} className="h-2 rounded-full bg-white/18" label={`Progresso do treinamento: ${training.partsDone} de ${countOf(training.parts, word)} ${training.parts === 1 ? 'concluído' : 'concluídos'}`} value={percentage} />
        {/* on the way, the bar says it all; the words are for who finished */}
        {isComplete && <p className="m-0 text-[0.9375rem] leading-snug font-semibold text-white/90">{getMotivation(percentage)}</p>}
      </div>

      {/* the way in, and beside it what it opens */}
      {nextTrack && <div className="flex min-w-0 flex-wrap items-center gap-x-5 gap-y-3 min-[561px]:flex-nowrap">
        <Link className={cn('group inline-flex shrink-0 min-h-12 items-center gap-2.5 rounded-full bg-signal px-6 text-base font-extrabold text-forest-deep no-underline shadow-[0_14px_28px_-14px_--alpha(var(--color-signal)/60%)]',
          'transition-[background-color,scale] duration-200 ease-out hover:bg-gold-148 active:scale-[0.97] focus-visible:outline-3! focus-visible:outline-offset-3! focus-visible:outline-white!')} to={path}>
          {resuming ? 'Continuar vídeo' : started ? `Começar o ${word.toLocaleLowerCase('pt-BR')}` : 'Começar agora'}
          <ArrowRight aria-hidden="true" className="size-5 transition-[translate] duration-200 ease-out motion-safe:group-hover:translate-x-1" strokeWidth={2.5} />
        </Link>
        <div className="grid min-w-0 gap-0.5 max-[560px]:order-first">
          <p className="m-0 line-clamp-2 text-base leading-snug font-bold text-white" data-no-translate="name">{lesson?.title ?? subject}</p>
          {(resuming || problem) && <p className="m-0 text-[0.875rem] leading-snug font-medium text-white/80" role={problem ? 'status' : undefined}>
            {resuming
              ? `Parou em ${formatDuration(lesson.lastPlaybackPositionMilliseconds)}${minutesLeft === null ? '' : ` · faltam ${minutesLeft} min`}`
              : problem}
          </p>}
        </div>
      </div>}

      {/* all that is open was watched: when the next day opens, in the place of the way in */}
      {!nextTrack && waiting && <div className="flex min-w-0 items-center gap-3.5 rounded-2xl bg-white/8 py-3 pr-5 pl-3 shadow-[inset_0_0_0_1px_rgb(255_255_255/14%)]" role="status">
        <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-full bg-signal text-forest-deep"><Lock className="size-5" strokeWidth={2.5} /></span>
        <div className="grid min-w-0 gap-0.5">
          <p className="m-0 text-base leading-snug font-bold text-white">{opensLine(waiting, word)}</p>
          <p className="m-0 line-clamp-2 text-[0.875rem] leading-snug font-medium text-white/80">{started ? 'Você está em dia.' : <span data-no-translate="name">{getTrackDisplayTitle(waiting.dayTitle ?? waiting.title)}</span>}</p>
        </div>
      </div>}
    </div>

    {/* the right of the stage: the place in the ranking stays in the top corner. The picture of what comes next keeps
        its place in the middle of what is left under it; the trophy sits right under the badge, centred on it.
        Without a badge, and on a narrow screen, this box steps aside and its pieces sit on the stage. */}
    <div className={!standing ? 'contents'
      : nextTrack ? 'grid min-w-0 grid-rows-[auto_minmax(0,1fr)] gap-4 self-stretch max-[800px]:contents'
        : 'grid w-fit min-w-0 content-start gap-3 self-start justify-self-end max-[800px]:contents'}>
      <RankingBadge className="justify-self-end max-[800px]:hidden" gold={isComplete} standing={standing} />
      {/* on a phone the way forward is the button, not a picture */}
      {nextTrack && <Link aria-hidden="true" className="group relative block aspect-video w-full self-center overflow-hidden rounded-[1.25rem] bg-forest-deep shadow-[0_26px_50px_-22px_rgb(0_0_0/75%),0_0_0_1px_rgb(255_255_255/14%)] transition-[translate] duration-300 ease-out motion-safe:hover:-translate-y-1 max-[800px]:hidden" tabIndex={-1} to={path}>
        <LessonPicture className="block size-full object-cover" cover={nextTrack.coverUrl ?? getCourseCover(nextTrack.title)} eager lesson={lesson} />
        <span className="absolute inset-0 bg-linear-to-t from-forest-deep/75 to-transparent to-55%" />
        <span className="absolute top-1/2 left-1/2 grid size-13 -translate-1/2 place-items-center rounded-full bg-signal text-forest-deep shadow-[0_10px_26px_rgb(0_0_0/45%)] transition-[scale] duration-200 ease-out motion-safe:group-hover:scale-110">
          <Play className="ml-1 size-6" fill="currentColor" strokeWidth={0} />
        </span>
        {started && <span className="absolute inset-x-4 bottom-3.5 h-1.5 overflow-hidden rounded-full bg-white/30"><span className="block h-full rounded-full bg-signal" style={{ width: `${getTrackProgress(nextTrack)}%` }} /></span>}
      </Link>}
      {isComplete && <div aria-hidden="true" className={cn('grid min-h-36 place-items-center', standing && 'min-[801px]:w-0 min-[801px]:min-w-full', podium ? podiumColor[podium] : 'text-mint')}>
        {/* first, second and third of the ranking: a gold, silver or bronze trophy, with the light of the badge passing over it */}
        <span className="relative block w-[min(100%,10rem)] overflow-hidden rounded-full">
          <svg className="block h-auto w-full" viewBox="0 0 140 140">
            <circle cx="70" cy="70" r="62" fill="currentColor" fillOpacity="0.1" stroke="currentColor" strokeOpacity="0.24" />
            <path d="M48 30h44v24c0 18-9 29-22 29S48 72 48 54V30Z" fill="currentColor" />
            <path d="M48 39H32v11c0 14 8 22 21 23M92 39h16v11c0 14-8 22-21 23" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="7" />
            <path d="M70 84v17M51 108h38" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="7" />
            <path d="m70 42 3.5 7 7.5 1-5.5 5.2 1.3 7.3-6.8-3.6-6.8 3.6 1.3-7.3-5.5-5.2 7.5-1L70 42Z" fill="var(--color-forest-deep)" />
          </svg>
          {podium && <span className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />}
        </span>
      </div>}
    </div>
  </section>;
}

/** When it happens and how much it has. */
function Facts({ training, className }: { training: Training; className?: string }) {
  return <div className={cn('flex flex-wrap gap-x-5 gap-y-1 text-[0.9375rem] leading-snug font-semibold text-white/80 tabular-nums max-[560px]:text-[0.875rem]', className)}>
    {training.period && <span className="inline-flex items-center gap-2"><CalendarDays aria-hidden="true" className="size-4 shrink-0 text-mint" strokeWidth={2.25} />{training.period}</span>}
    <span className="inline-flex items-center gap-2"><Film aria-hidden="true" className="size-4 shrink-0 text-mint" strokeWidth={2.25} />{training.stats}</span>
  </div>;
}

/** The videos of a day: they came with the home, unless the server does not send them with it yet; then they are asked for. */
function useDay(trackId: string | null, experiences: Readonly<Record<string, LearningExperience>>) {
  const known = trackId ? experiences[trackId] ?? null : null;
  const [asked, setAsked] = useState<LearningExperience | null>(null);
  const [problem, setProblem] = useState('');
  useEffect(() => {
    if (!trackId || known) return;
    let active = true;
    setAsked(null);
    setProblem('');
    getAssignedLearningTrack(trackId)
      .then(result => { if (active) setAsked(result); })
      .catch((failure: unknown) => { if (active) setProblem(getLearningErrorMessage(failure)); });
    return () => { active = false; };
  }, [trackId, known]);
  const experience = known ?? (asked && asked.track.id === trackId ? asked : null);
  return { experience, problem: experience ? '' : problem };
}
