import type { PlayerEvent } from '@sipat/video-player';
import type { LearnerDay } from './useLearnerDay';

/** What the day does with each thing the player tells. */
export function playerEventHandler({ countdown, saves, playerRef }: LearnerDay) {
  const { setIsPlaying, setGoingOn } = countdown;
  const { activeSession, savePlayback, handleVideoEnded, sendQuality, dropSession, dismissDayChanged } = saves;
  return function handlePlayerEvent(event: PlayerEvent): void | Promise<boolean> {
    switch (event.type) {
      case 'save':
        return savePlayback(event.reason, event.positionMs, event.range);
      case 'playing':
        setIsPlaying(true);
        dismissDayChanged();
        // watching the finished video again cancels the countdown
        setGoingOn(false);
        if (activeSession?.expiresAt && Date.parse(activeSession.expiresAt) <= Date.now()) {
          playerRef.current?.pause();
          dropSession('Sua sessão de vídeo expirou. Inicie uma nova sessão para continuar.');
        }
        return;
      case 'paused':
        setIsPlaying(false);
        return;
      case 'ended':
        setIsPlaying(false);
        handleVideoEnded();
        return;
      case 'seekBlocked':
        // the player itself says so over the video (seen in full screen too)
        return;
      case 'error':
        dropSession('Não foi possível carregar o vídeo. Verifique sua conexão e tente novamente.');
        return;
      case 'quality':
        sendQuality(event.summary);
        return;
    }
  };
}
