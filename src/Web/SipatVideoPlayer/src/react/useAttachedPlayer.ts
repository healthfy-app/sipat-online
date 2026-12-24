import { useEffect, useImperativeHandle, useLayoutEffect, useRef, useState, type ReactNode, type Ref, type RefObject } from 'react';
import { attachPlayer, type AttachedPlayer } from '../core/attach';
import type { Checkpoint } from '../core/checkpoints';
import type { PlayerEvent, PlayerEventHandler, SaveReason } from '../core/events';
import type { QualityLabel } from '../core/quality';
import type { PlayerRules } from '../core/rules';
import type { QualityPreference, SourceQuality, VideoSource } from '../core/sources';

export interface SipatVideoPlayerHandle {
  requestSave(reason: SaveReason): Promise<boolean>;
  play(): Promise<void>;
  pause(): void;
}

const sameSet = (a: ReadonlySet<string>, b: ReadonlySet<string>) => a.size === b.size && [...a].every(id => b.has(id));

/** Keeps attachPlayer on the `<video>` while the component lives, and gives the screen what it reports. */
export function useAttachedPlayer(video: RefObject<HTMLVideoElement | null>, player: {
  rules: PlayerRules | undefined;
  pauseAtCheckpoints: boolean;
  activity: ReactNode;
  handle: Ref<SipatVideoPlayerHandle> | undefined;
  /** What the listeners read when they need it: a change of these does not attach the player again. */
  latest: {
    onEvent: PlayerEventHandler | undefined;
    checkpoints: Checkpoint[];
    resumeAt: number | undefined;
    furthest: number | undefined;
    quality: QualityLabel;
    preference: QualityPreference;
    sources: VideoSource[];
  };
  onQualityChange: (sources: VideoSource[], quality: SourceQuality, automatic: boolean) => void;
}) {
  const { rules, pauseAtCheckpoints, activity, handle, onQualityChange } = player;
  const attached = useRef<AttachedPlayer | null>(null);
  const [failed, setFailed] = useState(false);
  const [fired, setFired] = useState<ReadonlySet<string>>(new Set());
  // how many jumps ahead the watch-in-order rule refused: the frame says so over the video at each one
  const [blocked, setBlocked] = useState(0);

  // Latest props for the long-lived listeners, so the player is not re-attached on every render.
  const latest = useRef({ ...player.latest, onQualityChange });
  latest.current = { ...player.latest, onQualityChange };

  const watchInOrder = rules?.watchInOrder;
  const fixedSpeed = rules?.fixedSpeed;
  // Attached in the layout phase: the first 'playing' or 'timeupdate' can come right after the commit.
  useLayoutEffect(() => {
    const element = video.current;
    if (!element) return;
    const syncFired = () => {
      const next = attached.current?.firedCheckpoints();
      if (next) setFired(current => sameSet(current, next) ? current : new Set(next));
    };
    const player = attachPlayer(element, {
      rules: { watchInOrder, fixedSpeed },
      resumeAt: latest.current.resumeAt,
      furthest: latest.current.furthest,
      quality: latest.current.quality,
      sources: latest.current.sources,
      preference: () => latest.current.preference,
      checkpoints: () => latest.current.checkpoints,
      pauseAtCheckpoints,
      onEvent: (event: PlayerEvent) => {
        if (event.type === 'error') setFailed(true);
        if (event.type === 'seekBlocked') setBlocked(count => count + 1);
        if (event.type === 'checkpoint') syncFired();
        if (event.type === 'qualityChange') latest.current.onQualityChange(latest.current.sources, event.quality, event.automatic);
        return latest.current.onEvent?.(event);
      },
    });
    attached.current = player;
    const syncEvents = ['timeupdate', 'seeked', 'ended'];
    syncEvents.forEach(name => element.addEventListener(name, syncFired));
    return () => {
      syncEvents.forEach(name => element.removeEventListener(name, syncFired));
      player.detach();
      if (attached.current === player) attached.current = null;
    };
  }, [video, watchInOrder, fixedSpeed, pauseAtCheckpoints]);

  const hadActivity = useRef(false);
  useEffect(() => {
    const has = Boolean(activity);
    if (hadActivity.current && !has) attached.current?.resumeAfterActivity();
    hadActivity.current = has;
  }, [activity]);

  useImperativeHandle(handle, () => ({
    requestSave: reason => attached.current?.requestSave(reason) ?? Promise.resolve(true),
    play: () => video.current?.play() ?? Promise.resolve(),
    pause: () => video.current?.pause(),
  }), [video]);

  return {
    attached,
    failed,
    fired,
    blocked,
    retry() {
      setFailed(false);
      attached.current?.retry();
    },
  };
}
