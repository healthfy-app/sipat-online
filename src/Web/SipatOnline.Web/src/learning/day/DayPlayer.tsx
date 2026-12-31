import { useMemo, type ReactNode, type RefObject } from 'react';
import type { LearningActivity, LearningLessonProgress } from '@/api';
import { ExternalVideoPlayer, SipatVideoPlayer, type PlayerEvent, type SipatVideoPlayerHandle } from '@sipat/video-player';
import type { VideoSession } from '../door/learnerDoor';
import { useLearnerDoor } from '../door/useLearnerDoor';
import LearnerButton from '../LearnerButton';
import { isExternalLesson } from './dayLessons';
import { PlayerFrame, PlayerState } from './PlayerStage';

// aula já concluída pode ser revista livremente; as demais só andam até onde a pessoa já assistiu
const furthestOf = (lesson: LearningLessonProgress) =>
  lesson.isCompleted ? Number.POSITIVE_INFINITY : lesson.lastPlaybackPositionMilliseconds / 1000;

/** The stage of the day: the house player, the provider's player, or why there is no video. */
export function DayPlayer({
  lesson, session, activities, playerRef, videoRef, onEvent, starting, error, onRetry, children,
}: {
  lesson: LearningLessonProgress | null;
  session: VideoSession | null;
  activities: LearningActivity[];
  playerRef: RefObject<SipatVideoPlayerHandle | null>;
  videoRef: RefObject<HTMLVideoElement | null>;
  onEvent: (event: PlayerEvent) => void | Promise<boolean>;
  starting: boolean;
  error: string;
  onRetry: () => void;
  /** Over and under the house player: the countdown. */
  children?: ReactNode;
}) {
  const { rules } = useLearnerDoor().playback;
  // the player reacts to new lists, so they only change when the session or the games do
  const sources = useMemo(() => session && (session.sources ?? [{ url: session.url, quality: null, fallbackUrl: null }])
    .map(source => ({ src: source.url, quality: source.quality ?? undefined, fallback: source.fallbackUrl ?? undefined })), [session]);
  const audioTracks = useMemo(() => session?.audioTracks?.map(track => ({ src: track.url, language: track.language, label: track.label, fallback: track.fallbackUrl ?? undefined })), [session]);
  const captions = useMemo(() => session?.captions?.map(caption => ({ src: caption.url, language: caption.language, label: caption.label })), [session]);
  const markers = useMemo(() => activities
    .filter(item => item.lessonId === lesson?.id && item.timeMilliseconds !== null)
    .map(item => ({ id: item.id, seconds: item.timeMilliseconds! / 1000, title: item.module.title, done: item.outcome !== null })), [activities, lesson?.id]);

  return (
    <PlayerFrame>
      {lesson?.isBonus ? (
        lesson.provider && lesson.externalId
          ? <ExternalVideoPlayer externalId={lesson.externalId} key={lesson.id}
            provider={lesson.provider} title={lesson.title} />
          : <PlayerState icon="!" live={false} text="Este vídeo extra não pôde ser aberto. Siga para o próximo." title="Vídeo indisponível" />
      ) : session && lesson && isExternalLesson(lesson) ? (
        <ExternalVideoPlayer
          externalId={lesson.externalId!}
          furthest={furthestOf(lesson)}
          key={`${lesson.id}-${session.sessionId}`}
          onEvent={onEvent}
          provider={lesson.provider!}
          ref={playerRef}
          resumeAt={lesson.lastPlaybackPositionMilliseconds / 1000}
          rules={rules}
          title={lesson.title}
        />
      ) : session && lesson ? (
        <>
          <SipatVideoPlayer
            audioTracks={audioTracks}
            signLanguage={session.signLanguageUrl}
            captions={captions}
            checkpoints={markers}
            furthest={furthestOf(lesson)}
            key={`${lesson.id}-${session.sessionId}`}
            onEvent={onEvent}
            pauseAtCheckpoints={false}
            ref={playerRef}
            resumeAt={lesson.lastPlaybackPositionMilliseconds / 1000}
            rules={rules}
            sources={sources!}
            title={lesson.title}
            videoRef={videoRef}
          />
          {children}
          {/* the demo notice stays over the player, clear of its bar */}
          {session.isDevelopmentDemo && (
            <p className="pointer-events-none absolute top-3 right-3 left-3 m-0 mx-auto w-fit max-w-[calc(100%-1.5rem)] rounded-[0.4375rem] border border-solid border-white/18 bg-moss-757/88 px-[0.6875rem] py-[0.4375rem] text-center text-[0.69rem] leading-[1.4] text-white opacity-92" role="note">
              Vídeo de demonstração. O progresso registrado aqui não comprova participação oficial.
            </p>
          )}
        </>
      ) : (
        <PlayerState
          icon={error ? '!' : '▶'}
          text={error || (starting ? 'Estamos preparando uma sessão segura de reprodução.' : 'Selecione um vídeo para começar.')}
          title={error ? 'Vídeo indisponível' : 'Preparando seu vídeo'}
        >
          {error && <LearnerButton onClick={onRetry}>Tentar novamente</LearnerButton>}
        </PlayerState>
      )}
    </PlayerFrame>
  );
}
