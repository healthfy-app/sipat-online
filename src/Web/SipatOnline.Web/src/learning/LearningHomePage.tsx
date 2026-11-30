import { useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { chosenTrainingKey, clearLinkedTraining, linkedTraining } from '@/trainings/trainingLink';
import { getCourseCover } from '@/courseCover';
import LessonPicture from './LessonPicture';
import {
  getAssignedLearningTrack,
  getLearningHome,
  listAssignedLearningTracks,
  type LearningExperience,
  type LearningHome,
  type LearningTrackCard,
} from '@/api';
import {
  getTrackDisplayTitle,
  getTrackMetadata,
  getResumeLesson,
  getRemainingCourseMinutes,
  getTrackPath,
  getTrackProgress,
  getOverallProgress,
  getMotivation,
  groupTracksByDay,
  sortTracksByProgram,
  formatDuration,
  getLearningErrorMessage,
  type LearningSummary,
} from './learningHelpers';
import { orderTrainings, pickDefaultTraining } from '@/trainings/defaultTraining';
import WeekVideos from './WeekVideos';
import { sipatPhase } from '@/sipatBuilder/sipatPhase';
import ProgressBar from './ProgressBar';
import LearnerBuddy from './buddy/LearnerBuddy';
import RankingBadge, { useRankingStanding } from '@/ranking/RankingBadge';
import { cn } from '@/lib/utils';

/** The trophy of the first three of the ranking: gold is the yellow of the ranking badge. The card's CSS colours it, so with ! */
const podiumColor = { 1: 'text-signal!', 2: 'text-[#d7dee4]!', 3: 'text-[#d9925a]!' } as const;
import './CourseCards.css';
import './LearningHero.css';

const firstArrivalKey = 'sipat:learning-arrived';
const roomyScreen = '(min-width: 1600px)';
/** whether the screen is wide enough for the character to stand in the middle of the card */
function useRoomyScreen() {
  const [roomy, setRoomy] = useState(() => typeof window.matchMedia === 'function' && window.matchMedia(roomyScreen).matches);
  useEffect(() => {
    if (typeof window.matchMedia !== 'function') return;
    const query = window.matchMedia(roomyScreen);
    const update = () => setRoomy(query.matches);
    query.addEventListener('change', update);
    return () => query.removeEventListener('change', update);
  }, []);
  return roomy;
}
// the training the participant picked stays picked for the session, also after opening a day and coming back

function readSessionFlag(key: string): string | null {
  try { return sessionStorage.getItem(key); } catch { return null; }
}

/**
 * The home as it was last seen on this device, by person: the page opens on it at once and the fresh answer replaces it
 * a moment later, so coming back never starts from an empty screen.
 */
const homeKey = (participantId: string) => `sipat:learning-home:${participantId}`;
function readHome(participantId?: string): LearningHome | null {
  if (!participantId) return null;
  try {
    const saved = JSON.parse(localStorage.getItem(homeKey(participantId)) ?? 'null') as LearningHome | null;
    return saved && Array.isArray(saved.tracks) && Array.isArray(saved.experiences) ? saved : null;
  } catch { return null; }
}
function writeHome(participantId: string | undefined, home: LearningHome) {
  if (!participantId) return;
  try { localStorage.setItem(homeKey(participantId), JSON.stringify(home)); } catch { /* no room or private mode: the page loads the usual way next time */ }
}

function writeSessionFlag(key: string, value: string) {
  try { sessionStorage.setItem(key, value); } catch { /* private mode: the cascade simply plays again */ }
}

export default function LearningHomePage({ participantName, participantId, setSummary }: {
  participantName?: string;
  /** Who is signed in: the home last seen is kept on the device under this person only. */
  participantId?: string;
  setSummary?: (summary: LearningSummary | null) => void;
}) {
  const [allTracks, setTracks] = useState<LearningTrackCard[]>([]);
  // each day with its videos, as they came with the home
  const [experiences, setExperiences] = useState<Record<string, LearningExperience>>({});
  const knownLessons = useMemo(() => Object.fromEntries(Object.entries(experiences).map(([id, experience]) => [id, experience.lessons])), [experiences]);
  const [chosenSipat, setChosenSipatState] = useState<string | null>(() => readSessionFlag(chosenTrainingKey));
  const setChosenSipat = (id: string) => { setChosenSipatState(id); writeSessionFlag(chosenTrainingKey, id); };
  // the training a link asked for, when this session started from one
  const [linked] = useState(() => linkedTraining());
  const [resumeExperience, setResumeExperience] = useState<LearningExperience | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingResume, setIsLoadingResume] = useState(false);
  const [error, setError] = useState('');
  const [resumeError, setResumeError] = useState('');
  const [retry, setRetry] = useState(0);
  const [shownMilestone, setShownMilestone] = useState<number | null>(null);
  // the first arrival of the session opens in a short cascade; later visits show the page at once
  const [isFirstArrival] = useState(() => readSessionFlag(firstArrivalKey) !== '1');
  const isArriving = isFirstArrival && !isLoading && !error;
  useEffect(() => {
    if (isArriving) writeSessionFlag(firstArrivalKey, '1');
  }, [isArriving]);

  // a participant can have several trainings, some at the same time: one is shown, the others are one tap away
  const sipats = Array.from(new Map(allTracks.map(track => [track.sipatEventId, track])).values())
    .map(track => {
      const event = { status: track.sipatStatus ?? 'Published', startsAt: track.sipatStartsAt ?? '', endsAt: track.sipatEndsAt ?? track.sipatStartsAt ?? '' };
      const parts = allTracks.filter(item => item.sipatEventId === track.sipatEventId);
      return {
        id: track.sipatEventId, title: track.sipatTitle ?? 'Treinamento', startsAt: event.startsAt, endsAt: event.endsAt, status: event.status,
        phase: sipatPhase(event, 1), hasDays: parts.some(item => !!item.dayTitle),
        // the training's cover, the same one its card in "Conteúdos" shows; without one, the same dark green as there
        cover: parts.find(item => item.sipatCoverUrl)?.sipatCoverUrl ?? null,
      };
    })
    .sort((a, b) => b.startsAt.localeCompare(a.startsAt));
  // the one shown first: among those running, the one that started first; then the next to start; then the most recent
  const currentSipat = sipats.find(item => item.id === chosenSipat) ?? pickDefaultTraining(sipats);
  // the link is for a training this person does not have (ended, cancelled, another company's): the home says so once
  const linkUnavailable = !!linked && !isLoading && !error && !sipats.some(item => item.id === linked);
  useEffect(() => { if (linked && !isLoading && !error) clearLinkedTraining(); }, [linked, isLoading, error]);
  const tracks = sipats.length > 1 && currentSipat ? allTracks.filter(track => track.sipatEventId === currentSipat.id) : allTracks;
  const overallProgress = getOverallProgress(tracks);
  const isFormationComplete = overallProgress >= 100;
  const completedCourses = tracks.filter(track => getTrackProgress(track) === 100).length;
  const totalLessons = tracks.reduce((total, track) => total + track.lessonCount, 0);
  const startedAnyCourse = tracks.some(track => getTrackProgress(track) > 0);
  const resumeTrack = tracks.find(track => getTrackProgress(track) > 0 && getTrackProgress(track) < 100) ?? null;
  const recommendedTrack = tracks.find(track => getTrackProgress(track) < 100) ?? null;
  const continueTrack = resumeTrack ?? recommendedTrack;
  const continueTitle = continueTrack ? getTrackDisplayTitle(continueTrack.title) : null;
  const recommendedTitle = recommendedTrack ? getTrackDisplayTitle(recommendedTrack.title) : null;
  const resumeLesson = resumeExperience
    ? getResumeLesson(resumeExperience.lessons)
    : null;
  const currentStepIndex = tracks.findIndex(track => getTrackProgress(track) > 0 && getTrackProgress(track) < 100);
  const activeStepIndex = currentStepIndex >= 0
    ? currentStepIndex
    : tracks.findIndex(track => getTrackProgress(track) < 100);
  const currentStepNumber = activeStepIndex >= 0 ? activeStepIndex + 1 : tracks.length;
  const milestone = overallProgress >= 100 ? 100 : overallProgress >= 50 ? 50 : overallProgress >= 25 ? 25 : null;

  useEffect(() => {
    setSummary?.(!isLoading && !error ? {
      percentage: overallProgress,
      completed: completedCourses,
      total: tracks.length,
    } : null);
  }, [setSummary, tracks, isLoading, error, overallProgress, completedCourses]);

  useEffect(() => {
    let active = true;
    const show = (home: LearningHome) => {
      setTracks(sortTracksByProgram(home.tracks.filter(track => track.sipatStatus !== 'Cancelled' && track.sipatStatus !== 'Draft')));
      setExperiences(Object.fromEntries(home.experiences.map(experience => [experience.track.id, experience])));
    };
    setError('');
    // what this person last saw shows at once; the fresh answer replaces it quietly
    const remembered = readHome(participantId);
    if (remembered) { show(remembered); setIsLoading(false); } else { setIsLoading(true); setTracks([]); setExperiences({}); }

    getLearningHome()
      // a server that does not have the single answer yet: the list alone, and each day asks for its videos
      .catch(async () => ({ tracks: await listAssignedLearningTracks(), experiences: [] }) as LearningHome)
      .then((home) => {
        if (active) {
          show(home);
          if (home.experiences.length > 0) writeHome(participantId, home);
        }
      })
      .catch((loadError: unknown) => {
        // with something on the screen already, a failed refresh stays quiet
        if (active && !remembered) {
          setError(getLearningErrorMessage(loadError));
        }
      })
      .finally(() => {
        if (active) {
          setIsLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, [retry, participantId]);

  useEffect(() => {
    if (!resumeTrack) {
      setResumeExperience(null);
      setResumeError('');
      setIsLoadingResume(false);
      return;
    }

    // the day came with the home: nothing to ask
    const known = experiences[resumeTrack.id];
    if (known) {
      setResumeExperience(known);
      setResumeError('');
      setIsLoadingResume(false);
      return;
    }

    let active = true;
    setResumeExperience(null);
    setResumeError('');
    setIsLoadingResume(true);
    getAssignedLearningTrack(resumeTrack.id)
      .then(experience => {
        if (active) {
          setResumeExperience(experience);
        }
      })
      .catch((loadError: unknown) => {
        if (active) {
          setResumeError(getLearningErrorMessage(loadError));
        }
      })
      .finally(() => {
        if (active) {
          setIsLoadingResume(false);
        }
      });

    return () => {
      active = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [resumeTrack?.id, experiences]);

  useEffect(() => {
    if (milestone === null || sessionStorage.getItem(`sipat-learning-milestone:${milestone}`)) {
      return;
    }
    sessionStorage.setItem(`sipat-learning-milestone:${milestone}`, 'shown');
    setShownMilestone(milestone);
  }, [milestone]);

  const continuePath = continueTrack
    ? `${getTrackPath(continueTrack, tracks)}${resumeTrack && resumeLesson ? `?lesson=${encodeURIComponent(resumeLesson.id)}` : ''}`
    : '';
  const remainingCourseMinutes = resumeExperience && resumeLesson
    ? getRemainingCourseMinutes(resumeExperience.lessons, resumeLesson)
    : null;
  const weekDays = groupTracksByDay(tracks, tracks);
  const roomy = useRoomyScreen();
  const dayMode = weekDays !== null;
  // a training delivered before the days existed has parts without a day: each part is shown as one block, in the
  // same layout as the days of the others (the old course list with filters is not shown to anyone any more)
  const weekBlocks = weekDays ?? tracks.map((track, index) => ({
    key: `part|${track.id}`, position: index + 1, title: getTrackDisplayTitle(track.title), tracks: [track],
    completed: getTrackProgress(track) === 100 ? 1 : 0, total: 1, percentage: getTrackProgress(track),
  }));
  const programDays = weekDays?.filter(day => day.position !== null) ?? [];
  const completedDays = programDays.filter(day => day.total > 0 && day.completed === day.total).length;
  // on arrival, the training shown is in sight in its row, also when it is far to the right on a phone (the page itself
  // does not move); a tap on another one brings that one into sight by itself
  const trainingsRow = useRef<HTMLElement>(null);
  const hasTrainingsRow = sipats.length > 1;
  useEffect(() => {
    const row = trainingsRow.current;
    const chosen = row?.querySelector<HTMLElement>('[aria-pressed="true"]');
    if (!row || !chosen) return;
    const offset = chosen.getBoundingClientRect().left - row.getBoundingClientRect().left;
    if (offset < 0 || offset + chosen.offsetWidth > row.clientWidth) row.scrollLeft += offset;
  }, [isLoading, hasTrainingsRow]);

  const buddyProgress = {
    done: dayMode ? completedDays : completedCourses,
    storageKey: `${participantId ?? 'device'}:${currentSipat?.id ?? 'all'}`,
    total: dayMode ? programDays.length : tracks.length,
  };
  // a wide screen has an empty middle in the card: the character stands there, large, on its platform.
  // On a narrower one it goes beside the main button, rising over the lines above instead of making the card taller.
  const sideBuddy = roomy ? null : <LearnerBuddy {...buddyProgress}
    className="-mt-28 h-44 w-40 max-[860px]:-mt-10 max-[860px]:h-24 max-[860px]:w-[5.25rem]" />;

  const firstName = participantName?.split(' ')[0];
  // once the formation has started, the greeting lives inside the green card instead of floating above it
  const heroGreets = startedAnyCourse && !isLoading && !error && tracks.length > 0;
  // the place in the games ranking, for the badge on the welcome card: asked for only when that card shows
  const rankingStanding = useRankingStanding(participantId, !isLoading && !error && tracks.length > 0);
  const place = rankingStanding?.position;
  const podium = place === 1 || place === 2 || place === 3 ? place : null;

  return (
    <main className={`learning-page learning-catalog${startedAnyCourse ? ' is-returning' : ''}${isArriving ? ' is-arriving' : ''}`}>
      {!heroGreets && <header className="learning-page-heading">
        {firstName && <p className="learning-catalog-greeting">Olá, {firstName}.</p>}
        <h1>{startedAnyCourse ? 'Bom te ver de volta.' : dayMode ? 'Seus treinamentos. Seu próximo passo.' : 'Seus cursos. Seu próximo passo.'}</h1>
        <p className="muted-copy">
          {startedAnyCourse
            ? 'Continue de onde parou e avance no seu ritmo.'
            : dayMode
              ? 'Explore os vídeos do seu treinamento e acompanhe seu progresso, no seu ritmo.'
              : 'Explore os cursos do seu treinamento e acompanhe cada conquista, no seu ritmo.'}
        </p>
        {/* with nothing to start there is no green box: the ranking is one tap away all the same */}
        {!isLoading && !error && tracks.length > 0 && !recommendedTrack && <RankingBadge className="mt-3" standing={rankingStanding} />}
      </header>}

      {/* the first visit on a device: the shape of the page while the answer comes, instead of a line of text on an empty screen */}
      {isLoading && <div aria-busy="true" className="grid gap-6" role="status">
        <span className="sr-only">Carregando o seu treinamento...</span>
        <div aria-hidden="true" className="h-56 animate-pulse rounded-[1.25rem] bg-[#e3e9e6] motion-reduce:animate-none max-[760px]:h-72" />
        <div aria-hidden="true" className="h-8 w-56 animate-pulse rounded-lg bg-[#e3e9e6] motion-reduce:animate-none" />
        <div aria-hidden="true" className="grid gap-4 rounded-[1.25rem] border border-[#dfe6e3] bg-white p-5">
          <div className="h-10 w-2/3 animate-pulse rounded-lg bg-[#e3e9e6] motion-reduce:animate-none" />
          <div className="grid grid-cols-5 gap-3 max-[1100px]:grid-cols-2">
            {[0, 1, 2, 3, 4].map(item => <div className="aspect-[4/3] animate-pulse rounded-xl bg-[#e3e9e6] motion-reduce:animate-none max-[1100px]:nth-[n+3]:hidden" key={item} />)}
          </div>
        </div>
      </div>}
      {linkUnavailable && <p className="m-0 rounded-xl bg-muted px-4 py-3 text-sm text-muted-foreground" role="status">O treinamento deste link não está disponível para você. Aqui estão os seus treinamentos.</p>}
      {error && (
        <div className="learning-state learning-error" role="alert">
          <p>{error}</p>
          <button className="button button-secondary" onClick={() => setRetry((value) => value + 1)} type="button">
            Tentar novamente
          </button>
        </div>
      )}
      {!isLoading && !error && tracks.length === 0 && (
        <section className="learning-empty">
          <span aria-hidden="true" className="learning-empty-mark">✓</span>
          <h2>Você ainda não tem um treinamento disponível</h2>
          <p>
            Sua empresa ainda não abriu o próximo treinamento. Assim que ele começar, os dias aparecem aqui — é só voltar a esta página.
          </p>
        </section>
      )}
      {!isLoading && !error && tracks.length > 0 && <>
        {!startedAnyCourse && recommendedTrack && (
          <section aria-label="Comece seu treinamento" className="learning-catalog-first-hero">
            <div className="learning-catalog-first-progress">
              <div
                aria-label={`Progresso do treinamento: ${overallProgress}% concluído`}
                aria-valuemax={100}
                aria-valuemin={0}
                aria-valuenow={overallProgress}
                aria-valuetext={`${overallProgress}% concluído`}
                className="learning-catalog-overview-ring"
                role="progressbar"
                style={{ background: `conic-gradient(var(--learner-highlight) ${overallProgress}%, var(--learner-progress-track) 0)` }}
              >
                <span>{overallProgress}%</span>
              </div>
              <div className="learning-catalog-progress">
                <h2>Seu treinamento</h2>
                <p>{dayMode
                  ? `${completedDays} de ${programDays.length} ${programDays.length === 1 ? 'dia concluído' : 'dias concluídos'}`
                  : `${completedCourses} de ${tracks.length} cursos concluídos`} · {totalLessons} vídeos</p>
                <p className="learning-catalog-first-note">{getMotivation(overallProgress)}</p>
              </div>
            </div>
            {/* the place in the games ranking lives in the green box, in its top corner as on the welcome card; where the
                box is too narrow for that, after the way in. The character stands behind it. */}
            <div className="learning-catalog-first-next relative @container">
              {roomy && <LearnerBuddy {...buddyProgress} stage className="absolute top-1/2 right-6 h-[13.5rem] w-[17rem] -translate-y-1/2" />}
              <div className="relative z-10 flex w-full items-center justify-between gap-4">
                <p className="learning-catalog-eyebrow">Comece por aqui</p>
                <RankingBadge className="hidden @min-[26rem]:inline-flex" standing={rankingStanding} />
              </div>
              <h2>{recommendedTitle ?? recommendedTrack.title}</h2>
              <p>{getTrackMetadata(recommendedTrack)}</p>
              <div className="flex items-end justify-between gap-3 self-stretch">
                <Link className="learning-catalog-feature-action" to={getTrackPath(recommendedTrack, tracks)}>
                  Começar agora <span aria-hidden="true">→</span>
                </Link>
                {sideBuddy}
              </div>
              <RankingBadge className="mt-1 @min-[26rem]:hidden" standing={rankingStanding} />
            </div>
          </section>
        )}

        {startedAnyCourse && (
          <section
            aria-label={isFormationComplete ? 'Treinamento concluído' : 'Treinamento em andamento'}
            className={`learning-resume-hero learning-formation-hero${isFormationComplete ? '' : ' is-in-progress'}`}
          >
            <div className="learning-resume-content relative">
              {/* in the middle of what is free between the text and the picture on the right */}
              {roomy && <LearnerBuddy {...buddyProgress} stage
                className={`absolute top-1/2 left-[calc(35rem+(100%-35rem)/2)] -translate-x-1/2 -translate-y-1/2 ${isFormationComplete ? 'h-[14rem] w-[18rem]' : 'h-[23rem] w-[24rem]'}`} />}
              <div className="learning-hero-greeting">
                {firstName && <p className="learning-hero-hello">Olá, {firstName}.</p>}
                <h1>{isFormationComplete ? 'Treinamento concluído. Parabéns!' : 'Bom te ver de volta.'}</h1>
                <p className="learning-hero-lead">
                  {isFormationComplete
                    ? 'Você terminou todos os cursos do seu treinamento. Seus certificados estão disponíveis.'
                    : 'Continue de onde parou e avance no seu ritmo.'}
                </p>
                {/* the place in the games ranking, on a narrow screen: under the greeting (a wide one has it on the right, see below) */}
                <RankingBadge className="mt-2 justify-self-start min-[801px]:hidden" gold={isFormationComplete} standing={rankingStanding} />
              </div>
              <div className="learning-completion-progress">
                <div className="learning-completion-progress-heading">
                  <span>{dayMode ? `${completedDays} de ${programDays.length} ${programDays.length === 1 ? 'dia concluído' : 'dias concluídos'}` : `Passo ${currentStepNumber} de ${tracks.length}`}</span>
                  <strong>{overallProgress}% do treinamento</strong>
                </div>
                <ProgressBar
                  label={`Progresso do treinamento: ${completedCourses} de ${tracks.length} cursos concluídos`}
                  value={overallProgress}
                />
                <p className="learning-completion-motivation">{getMotivation(Math.max(1, overallProgress))}</p>
              </div>
              {!isFormationComplete && continueTrack && (
                <>
                  {continueTrack.dayTitle && <p className="learning-hero-day">{continueTrack.dayTitle}</p>}
                  <p className="learning-formation-current-course">
                    {resumeTrack && resumeLesson ? `${dayMode ? 'Vídeo' : 'Aula'} ${resumeLesson.position} · ` : ''}
                    {continueTitle ?? continueTrack.title}
                  </p>
                  {resumeTrack && resumeLesson
                    ? <p>
                        Você parou em {formatDuration(resumeLesson.lastPlaybackPositionMilliseconds)}
                        {remainingCourseMinutes !== null && ` · faltam ${remainingCourseMinutes} min para terminar o ${dayMode ? 'dia' : 'curso'}`}
                      </p>
                    : resumeTrack && isLoadingResume
                      ? <p role="status">Carregando o ponto em que você parou...</p>
                      : resumeTrack && resumeError
                        ? <p role="status">{resumeError} Abra o curso para continuar.</p>
                        : <p>{resumeTrack ? 'Continue seu curso no seu ritmo.' : 'Comece por este curso para avançar no treinamento.'}</p>}
                  <div className="flex items-end justify-between gap-3 self-stretch">
                    <Link className="learning-catalog-feature-action" to={continuePath}>
                      {resumeTrack ? 'Continuar vídeo' : dayMode ? 'Começar o dia' : 'Começar curso'} <span aria-hidden="true">→</span>
                    </Link>
                    {sideBuddy}
                  </div>
                </>
              )}
            </div>
            {/* the right of the card: the place in the ranking stays in the top corner. The picture of what comes next keeps
                its place in the middle of what is left under it; the trophy sits right under the badge, centred on it.
                Without a badge, and on a narrow screen, this box steps aside and its pieces sit in the card as they always did. */}
            <div className={!rankingStanding ? 'contents'
              : isFormationComplete ? 'grid w-fit min-w-0 content-start gap-3 self-start justify-self-end max-[800px]:contents'
                : 'grid min-w-0 grid-rows-[auto_minmax(0,1fr)] gap-4 self-stretch max-[800px]:contents'}>
            <RankingBadge className="justify-self-end max-[800px]:hidden" gold={isFormationComplete} standing={rankingStanding} />
            {!isFormationComplete && continueTrack && (
              <Link aria-hidden="true" className="learning-resume-cover learning-hero-cover self-center" tabIndex={-1} to={continuePath}>
                <LessonPicture cover={continueTrack.coverUrl ?? getCourseCover(continueTrack.title)} eager
                  lesson={resumeTrack ? resumeLesson : null} />
                <span className="learning-resume-play">
                  <svg viewBox="0 0 16 16"><path d="M5 3v10l8-5z" fill="currentColor" /></svg>
                </span>
                <span className="learning-hero-cover-bar"><span style={{ width: `${getTrackProgress(continueTrack)}%` }} /></span>
              </Link>
            )}
            {isFormationComplete && (
              <div aria-hidden="true" className={cn('learning-completion-illustration', rankingStanding && 'min-[801px]:w-0 min-[801px]:min-w-full',
                podium && podiumColor[podium])}>
                {/* first, second and third of the ranking: a gold, silver or bronze trophy, with the light of the badge passing over it */}
                <span className="relative block w-[min(100%,10rem)] overflow-hidden rounded-full">
                <svg className="block w-full!" viewBox="0 0 140 140">
                  <circle cx="70" cy="70" r="62" fill="currentColor" fillOpacity="0.1" stroke="currentColor" strokeOpacity="0.24" />
                  <path d="M48 30h44v24c0 18-9 29-22 29S48 72 48 54V30Z" fill="currentColor" />
                  <path d="M48 39H32v11c0 14 8 22 21 23M92 39h16v11c0 14-8 22-21 23" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="7" />
                  <path d="M70 84v17M51 108h38" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="7" />
                  <path d="m70 42 3.5 7 7.5 1-5.5 5.2 1.3 7.3-6.8-3.6-6.8 3.6 1.3-7.3-5.5-5.2 7.5-1L70 42Z" fill="var(--learner-deep)" />
                </svg>
                {podium && <span className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />}
                </span>
              </div>
            )}
            </div>
          </section>
        )}

        {/* the trainings of the participant, in one row, each with its photo: the current one is shown, the others are one
            tap away. Many trainings scroll sideways (most participants are on a phone), and a bar in the portal's green says
            there is more to the right: a rounded one where the browser lets it be drawn (Chrome, Edge, Safari), the thin
            one in the same colors in Firefox. */}
        {sipats.length > 1 && currentSipat && <nav aria-label="Treinamentos" ref={trainingsRow}
          className="mb-4 flex snap-x snap-proximity gap-2 overflow-x-auto overscroll-x-contain pt-0.5 pb-3 [&::-webkit-scrollbar]:h-2 [&::-webkit-scrollbar-thumb]:rounded-full [&::-webkit-scrollbar-thumb]:bg-[var(--learner-forest)] [&::-webkit-scrollbar-thumb:hover]:bg-[var(--learner-action)] [&::-webkit-scrollbar-track]:rounded-full [&::-webkit-scrollbar-track]:bg-[var(--learner-border)] [@supports_not_selector(::-webkit-scrollbar)]:[scrollbar-color:var(--learner-forest)_var(--learner-border)] [@supports_not_selector(::-webkit-scrollbar)]:[scrollbar-width:thin]">
          {orderTrainings(sipats).map(item => <button aria-pressed={item.id === currentSipat.id} key={item.id} type="button"
            className="group grid min-h-16 shrink-0 cursor-pointer snap-start grid-cols-[auto_auto] items-center gap-3 rounded-[14px] border border-[var(--learner-border)] bg-[var(--learner-surface)] py-2.5 pr-5 pl-2.5 text-left text-[var(--learner-forest)] transition-colors hover:border-[var(--learner-forest)] focus-visible:outline-3 focus-visible:outline-offset-2 focus-visible:outline-[var(--learner-progress-accent)] aria-pressed:border-[var(--learner-forest)] aria-pressed:bg-[var(--learner-forest)] aria-pressed:text-white"
            onClick={event => { setChosenSipat(item.id); event.currentTarget.scrollIntoView?.({ behavior: 'smooth', block: 'nearest', inline: 'nearest' }); }}>
            {item.cover
              ? <img alt="" className="h-12 w-[4.5rem] rounded-[10px] bg-[var(--learner-canvas)] object-cover" decoding="async" loading="lazy" src={item.cover} />
              : <span aria-hidden="true"
                  className="grid h-11 w-16 place-items-center rounded-[10px] bg-forest text-lg font-extrabold text-white group-aria-pressed:bg-forest-deep group-aria-pressed:ring-1 group-aria-pressed:ring-white/20">
                  {item.title.trim().charAt(0).toLocaleUpperCase('pt-BR')}
                </span>}
            <span className="grid min-w-0 gap-0.5">
              <strong className="whitespace-nowrap text-base font-extrabold">{item.title}</strong>
              <span className="text-[0.8125rem] font-semibold text-[var(--learner-text-secondary)] group-aria-pressed:text-white/80">
                {item.phase === 'running' ? 'Em andamento' : item.phase === 'published' ? 'Em breve' : 'Concluído'}
              </span>
            </span>
          </button>)}
        </nav>}

        {startedAnyCourse && shownMilestone !== null && shownMilestone < 100 && (
          <p className="learning-milestone" role="status">
            {shownMilestone === 25
              ? completedCourses > 0
                ? `Você concluiu ${completedCourses} ${completedCourses === 1 ? 'curso' : 'cursos'}. Falta pouco para a metade do treinamento.`
                : 'Você já avançou no treinamento. Continue no seu ritmo.'
              : 'Você chegou à metade do treinamento. Continue no seu ritmo.'}
          </p>
        )}

        {/* one per training: another training opens with its own days closed, the first one open */}
        {weekBlocks.length > 0 && <WeekVideos allTracks={tracks} days={weekBlocks} key={currentSipat?.id ?? 'all'}
          known={Object.keys(knownLessons).length > 0 ? knownLessons : undefined} />}

      </>}
    </main>
  );
}
