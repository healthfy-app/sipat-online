import { createCoverage } from './coverage';
import type { PlayerEvent, PlayerEventHandler, SaveReason } from './events';
import type { ProviderCallbacks, ProviderControl } from './externalApi';
import { createPlayerSaves } from './playerSaves';
import { enforcedRate, type PlayerRules } from './rules';
import { createMilestoneWatch } from './saveSchedule';
import { clamp, toMs } from './time';

interface ExternalTrackerOptions {
  rules?: PlayerRules;
  resumeAt?: number;
  furthest?: number;
  onEvent: PlayerEventHandler;
}

export interface ExternalTracker {
  /** The callbacks to give `connectProvider`. */
  callbacks: ProviderCallbacks;
  /** The provider's commands, once it is ready. */
  connect(control: ProviderControl): void;
  requestSave(reason: SaveReason): Promise<boolean>;
  pause(): void;
  play(): void;
  detach(): void;
}

/** A sample further than this from the last one is a jump (seek), not playback. */
const JUMP_S = 2;

/**
 * The same coverage, watch-in-order, fixed speed and save events as `attachPlayer`, for a YouTube or Vimeo player
 * followed through its API: the provider reports times; a jump past what was watched is sent back.
 */
export function createExternalTracker(options: ExternalTrackerOptions): ExternalTracker {
  const rules = options.rules ?? {};
  const coverage = createCoverage(options.furthest ?? 0);
  let control: ProviderControl | null = null;
  let duration = 0;
  let last = options.resumeAt ?? 0;
  let playing = false;
  let played = false; // the video played at least once here: before that there is nothing to save
  let detached = false;

  const emit = (event: PlayerEvent) => { if (!detached) return options.onEvent(event); };
  const position = () => clamp(last, 0, duration || Infinity);

  const { save, saveOnLeaving } = createPlayerSaves({
    coverage, emit,
    positionS: position,
    durationS: () => duration,
    played: () => played,
    detached: () => detached,
    lastSavedMs: toMs(last),
  });

  /** A time the provider reported while playing; a step back closes the range so far, which is saved like a seek's. */
  function sample(currentS: number) {
    const jumped = coverage.onTimeUpdate(clamp(currentS, 0, duration || Infinity));
    if (jumped) void save('seeked', { positionMs: jumped.endMs, range: jumped });
  }
  const passedMilestone = createMilestoneWatch();

  /** Whether the sample was a jump, and what came of it: a blocked one goes back, an allowed one closes the range watched so far. */
  function handleJump(currentS: number): 'blocked' | 'allowed' | null {
    if (Math.abs(currentS - last) <= JUMP_S) return null;
    if (rules.watchInOrder && currentS > Math.max(coverage.furthestS, last) + 1) {
      const back = Math.max(coverage.furthestS, 0);
      control?.seek(back);
      emit({ type: 'seekBlocked' });
      last = back;
      return 'blocked';
    }
    const closed = coverage.onSeeking(currentS);
    last = currentS;
    if (closed && closed.endMs > closed.startMs) void save('seeked', { positionMs: closed.endMs, range: closed });
    return 'allowed';
  }

  const callbacks: ProviderCallbacks = {
    ready(durationS) {
      duration = durationS > 0 ? durationS : 0;
    },
    play(currentS) {
      played = true;
      if (handleJump(currentS)) { playing = true; emit({ type: 'playing' }); return; }
      playing = true;
      coverage.onPlaying(currentS);
      last = currentS;
      emit({ type: 'playing' });
    },
    pause(currentS) {
      if (!handleJump(currentS)) {
        if (playing) sample(currentS);
        last = currentS;
      }
      playing = false;
      emit({ type: 'paused' });
      void save('pause');
    },
    ended(currentS) {
      const end = duration || currentS;
      const jump = handleJump(end);
      playing = false;
      // dragged to the end past what was watched: it went back, so nothing ended
      if (jump === 'blocked') { emit({ type: 'paused' }); return; }
      if (!jump) {
        sample(end);
        last = end;
      }
      void save('ended').then(() => { emit({ type: 'ended' }); });
    },
    time(currentS) {
      if (handleJump(currentS)) return;
      if (playing) sample(currentS);
      last = currentS;
      if (playing && passedMilestone(position(), duration)) void save('milestone');
    },
    rate(rate) {
      const wanted = enforcedRate(rules, rate);
      if (wanted !== rate) control?.setRate(wanted);
    },
  };

  const onVisibility = () => { if (document.visibilityState === 'hidden') void save('hidden'); };
  document.addEventListener('visibilitychange', onVisibility);

  return {
    callbacks,
    connect(next) {
      control = next;
      if (rules.fixedSpeed) next.setRate(1);
    },
    requestSave: reason => save(reason),
    pause: () => control?.pause(),
    play: () => control?.play(),
    detach() {
      if (detached) return;
      saveOnLeaving();
      detached = true;
      document.removeEventListener('visibilitychange', onVisibility);
      control?.destroy();
    },
  };
}
