import { useEffect, type RefObject } from 'react';

interface WakeLockSentinelLike { release(): Promise<void>; addEventListener?(type: 'release', listener: () => void): void }
interface WakeLockLike { request(type: 'screen'): Promise<WakeLockSentinelLike> }

/**
 * Keeps the screen on while the video plays: a phone left on a table does not dim in the middle of a lesson. The
 * browser may refuse (battery saver, an old browser) and takes the lock back whenever the page is hidden; both are
 * fine, the video simply plays as before.
 */
export function useScreenAwake(videoRef: RefObject<HTMLVideoElement | null>) {
  useEffect(() => {
    const video = videoRef.current;
    const wakeLock = typeof navigator === 'undefined' ? undefined : (navigator as Navigator & { wakeLock?: WakeLockLike }).wakeLock;
    if (!video || !wakeLock) return;
    let held: WakeLockSentinelLike | null = null;
    let wanted = false;
    let asking = false;

    const acquire = () => {
      wanted = true;
      if (held || asking || document.visibilityState !== 'visible') return;
      asking = true;
      wakeLock.request('screen').then(lock => {
        asking = false;
        if (!wanted) { void lock.release().catch(() => undefined); return; }
        held = lock;
        lock.addEventListener?.('release', () => { if (held === lock) held = null; });
      }, () => { asking = false; });
    };
    const release = () => {
      wanted = false;
      const lock = held;
      held = null;
      void lock?.release().catch(() => undefined);
    };
    // the browser drops the lock when the page is hidden: ask again when it is back and the video still plays
    const onVisible = () => { if (document.visibilityState === 'visible' && wanted) acquire(); };

    video.addEventListener('playing', acquire);
    video.addEventListener('pause', release);
    video.addEventListener('ended', release);
    document.addEventListener('visibilitychange', onVisible);
    if (!video.paused && !video.ended) acquire();
    return () => {
      video.removeEventListener('playing', acquire);
      video.removeEventListener('pause', release);
      video.removeEventListener('ended', release);
      document.removeEventListener('visibilitychange', onVisible);
      release();
    };
  }, [videoRef]);
}
