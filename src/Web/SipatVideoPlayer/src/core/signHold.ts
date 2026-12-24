// The video stopped for the avatar: its speed set to 0 and put back, and whether this browser does that as asked.

/** How far a video stopped for the avatar may still go before the stop is taken as not obeyed (s). */
const slipSeconds = 0.5;
/** How long after it is let go a video must be moving again (ms). */
const restartMs = 2000;

/**
 * Whether this browser stops a playing video for the avatar and lets it go again (its speed set to 0, and back). It
 * is found out on the first stop: where that does not hold, no video is stopped again in this tab, and the avatar
 * signs what it has time for.
 */
const refusedKey = 'sipat-player-libras-wait-refused';
export function stopsObeyed(): boolean {
  try { return window.sessionStorage.getItem(refusedKey) === null; } catch { return true; }
}

export function createSignHold(video: HTMLVideoElement, player: {
  /** The video is stopped for the avatar, or goes again. */
  onWaiting: (waiting: boolean) => void;
  /** This browser does not stop the video as asked. */
  onRefused: () => void;
}) {
  // the video stopped for the avatar: the speed it had, where it stopped, and when and where it was let go
  let held = false;
  let pace = 1;
  let heldFrom = 0;
  let freedAt = 0;
  let freedFrom = 0;

  const hold = (on: boolean) => {
    if (on) {
      if (!held) { held = true; pace = video.playbackRate || 1; heldFrom = video.currentTime; freedAt = 0; player.onWaiting(true); }
      // again, when something else set the speed meanwhile (another quality of the video, the rule of fixed speed)
      if (video.playbackRate !== 0) {
        try { video.playbackRate = 0; } catch { /* a browser that refuses it is found out just below */ }
        if (video.playbackRate !== 0) refuse();
      }
    } else if (held) {
      held = false;
      if (video.playbackRate === 0) video.playbackRate = pace;
      freedAt = Date.now();
      freedFrom = video.currentTime;
      player.onWaiting(false);
    }
  };
  /** This browser does not stop the video as asked: it is not stopped again, here or in the next videos. */
  const refuse = () => {
    try { window.sessionStorage.setItem(refusedKey, '1'); } catch { /* private mode: it is found out again in the next video */ }
    player.onRefused();
    hold(false);
  };

  return {
    hold,
    refuse,
    held: () => held,
    /** The speed the video plays at when it is not stopped. */
    speed: () => held ? pace : video.playbackRate || 1,
    /** A stopped video that went on anyway. */
    slipped: (time: number) => held && time - heldFrom > slipSeconds,
    /** Let go and still standing: the speed did not come back. Answered once, when the time to move is over. */
    standsStill(): boolean {
      if (!freedAt || Date.now() - freedAt <= restartMs) return false;
      const standing = video.currentTime - freedFrom < 0.05 && video.readyState >= 3;
      freedAt = 0;
      return standing;
    },
    /** The video is not expected to move now: the participant stopped it, or jumped. */
    forgetRestart() { freedAt = 0; },
  };
}
