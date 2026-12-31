import { ArrowLeft } from 'lucide-react';
import { useEffect, useMemo, useState } from 'react';
import { Link, Navigate } from 'react-router-dom';
import { cn } from '@/lib/utils';
import { useRankingStanding } from '@/ranking/RankingBadge';
import { useCoverArrival, useCoverTravel } from '@/learning/coverTravel';
import { useLearnerDoor } from '@/learning/door/useLearnerDoor';
import { getTrackDisplayTitle, getTrackProgress, groupTracksByDay, type LearningSummary } from '@/learning/learningHelpers';
import { stage } from '@/learning/Stage';
import { TrainingHero } from './TrainingHero';
import { countOf, findTraining, groupTrainings, type Training } from '@/learning/trainings';
import { useLearningHome } from '@/learning/useLearningHome';
import WeekVideos from './WeekVideos';
import LearnerButton from '@/learning/LearnerButton';
import { errorPanel, errorText, learningPage } from '@/learning/pageStyles';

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
  const { paths } = useLearnerDoor();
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
  if (!training && isFresh) return <Navigate replace state={{ unavailable: allTracks.length > 0 }} to={paths.list} />;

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
      <TrainingHero back={<Link className={cn('inline-flex min-h-11 w-fit items-center gap-2 rounded-full bg-white/10 pr-4.5 pl-3.5 text-[0.9375rem] font-bold text-white no-underline shadow-[inset_0_0_0_1px_rgb(255_255_255/14%)]',
        'transition-[background-color,scale] duration-200 ease-out hover:bg-white/18 active:scale-[0.97] focus-visible:outline-3! focus-visible:outline-offset-2! focus-visible:outline-signal!')}
        onClick={event => travel(event, training.id)} to={paths.list}><ArrowLeft aria-hidden="true" className="size-[1.125rem]" strokeWidth={2.5} /> Meus treinamentos</Link>}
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
