import { useMemo, type ReactNode, type RefObject } from 'react';
import type { LearningActivity, LearningLessonProgress, LearningPlaybackSession } from '@/api';
import { ExternalVideoPlayer, SipatVideoPlayer, type PlayerEvent, type SipatVideoPlayerHandle } from '@sipat/video-player';
import { isExternalLesson } from './dayLessons';

// aula já concluída pode ser revista livremente; as demais só andam até onde a pessoa já assistiu
const furthestOf = (lesson: LearningLessonProgress) =>
  lesson.isCompleted ? Number.POSITIVE_INFINITY : lesson.lastPlaybackPositionMilliseconds / 1000;
const orderRules = { watchInOrder: true, fixedSpeed: true };

/** The stage of the day: the house player, the provider's player, or why there is no video. */
export function DayPlayer({
  lesson, session, activities, playerRef, videoRef, onEvent, starting, error, onRetry, children,
}: {
  lesson: LearningLessonProgress | null;
  session: LearningPlaybackSession | null;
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
  // the player reacts to new lists, so they only change when the session or the games do
  const sources = useMemo(() => session && (session.sources ?? [{ url: session.url, quality: null, fallbackUrl: null }])
    .map(source => ({ src: source.url, quality: source.quality ?? undefined, fallback: source.fallbackUrl ?? undefined })), [session]);
  const audioTracks = useMemo(() => session?.audioTracks?.map(track => ({ src: track.url, language: track.language, label: track.label })), [session]);
  const captions = useMemo(() => session?.captions?.map(caption => ({ src: caption.url, language: caption.language, label: caption.label })), [session]);
  const markers = useMemo(() => activities
    .filter(item => item.lessonId === lesson?.id && item.timeMilliseconds !== null)
    .map(item => ({ id: item.id, seconds: item.timeMilliseconds! / 1000, title: item.module.title, done: item.outcome !== null })), [activities, lesson?.id]);

  return (
    <div className="learning-player-frame day-player">
      {lesson?.isBonus ? (
        lesson.provider && lesson.externalId
          ? <ExternalVideoPlayer externalId={lesson.externalId} key={lesson.id}
            provider={lesson.provider} title={lesson.title} />
          : <div className="learning-player-state" role="alert">
            <span aria-hidden="true" className="learning-player-icon">!</span>
            <h2>Vídeo indisponível</h2>
            <p>Este vídeo extra não pôde ser aberto. Siga para o próximo.</p>
          </div>
      ) : session && lesson && isExternalLesson(lesson) ? (
        <ExternalVideoPlayer
          externalId={lesson.externalId!}
          furthest={furthestOf(lesson)}
          key={`${lesson.id}-${session.sessionId}`}
          onEvent={onEvent}
          provider={lesson.provider!}
          ref={playerRef}
          resumeAt={lesson.lastPlaybackPositionMilliseconds / 1000}
          rules={orderRules}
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
            rules={orderRules}
            sources={sources!}
            title={lesson.title}
            videoRef={videoRef}
          />
          {children}
          {session.isDevelopmentDemo && (
            <p className="learning-demo-notice" role="note">
              Vídeo de demonstração. O progresso registrado aqui não comprova participação oficial.
            </p>
          )}
        </>
      ) : (
        <div className="learning-player-state" aria-live="polite" role={error ? 'alert' : 'status'}>
          <span aria-hidden="true" className="learning-player-icon">
            {error ? '!' : '▶'}
          </span>
          <h2>{error ? 'Vídeo indisponível' : 'Preparando seu vídeo'}</h2>
          <p>
            {error || (starting
              ? 'Estamos preparando uma sessão segura de reprodução.'
              : 'Selecione um vídeo para começar.')}
          </p>
          {error && (
            <button
              className="button button-secondary"
              onClick={onRetry}
              type="button"
            >
              Tentar novamente
            </button>
          )}
        </div>
      )}
    </div>
  );
}
