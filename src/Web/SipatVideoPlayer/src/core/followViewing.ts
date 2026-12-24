// What the viewer does with the video (play, pause, jumps, speed, the end): the rules, the coverage and the saves.

import type { ListenToVideo } from './attachTypes';
import type { createCoverage } from './coverage';
import type { PlayerEvent, SaveReason, WatchedRange } from './events';
import type { createFileSwitch } from './fileSwitch';
import { bounceNativeSeek, enforcedRate, type PlayerRules } from './rules';
import { createMilestoneWatch } from './saveSchedule';
import type { createStorageWatch } from './storageWatch';
import { clamp } from './time';

export function followViewing(video: HTMLVideoElement, on: ListenToVideo, player: {
  rules: PlayerRules;
  coverage: ReturnType<typeof createCoverage>;
  file: ReturnType<typeof createFileSwitch>;
  watch: ReturnType<typeof createStorageWatch>;
  emit: (event: PlayerEvent) => unknown;
  durationS: () => number;
  positionS: () => number;
  save: (reason: SaveReason, snapshot?: { positionMs: number; range: WatchedRange | null }) => Promise<boolean>;
}) {
  const { rules, coverage, file, watch, emit, durationS, positionS, save } = player;
  let played = false; // the video played at least once in this player: before that there is nothing to save

  on('ratechange', () => {
    const rate = enforcedRate(rules, video.playbackRate);
    if (rate !== video.playbackRate) video.playbackRate = rate;
  });
  on('playing', () => {
    watch.progressed();
    watch.dataBack();
    if (file.current()) return;
    played = true;
    coverage.onPlaying(video.currentTime);
    emit({ type: 'playing' });
  });
  const passedMilestone = createMilestoneWatch();
  on('timeupdate', () => {
    if (file.current() || video.paused || video.seeking) return;
    const position = clamp(video.currentTime, 0, durationS() || Infinity);
    // a jump the browser did not announce: the stretch before it is saved like a seek's
    const jumped = coverage.onTimeUpdate(position);
    if (jumped) void save('seeked', { positionMs: jumped.endMs, range: jumped });
    if (passedMilestone(position, durationS())) void save('milestone');
  });
  on('seeking', () => {
    if (file.current()) return;
    const back = bounceNativeSeek(rules, video.currentTime, coverage.furthestS);
    if (back !== null) {
      video.currentTime = back;
      emit({ type: 'seekBlocked' });
      return;
    }
    const closed = coverage.onSeeking(positionS());
    if (closed) void save('seeked', { positionMs: closed.endMs, range: closed });
  });
  // the seek itself sends nothing: what it closed went at 'seeking', and the new place goes with the next save
  on('seeked', () => {
    file.seeked();
  });
  on('pause', () => {
    watch.dataBack();
    if (file.current()) return;
    emit({ type: 'paused' });
    void save('pause');
  });
  on('ended', () => { if (file.current()) return; void save('ended').then(() => { emit({ type: 'ended' }); }); });

  return { played: () => played };
}
