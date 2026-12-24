// The file on its way: where the video starts once its length is known, and what the watch of the storage is told.

import type { ListenToVideo } from './attachTypes';
import type { createFileSwitch } from './fileSwitch';
import type { createRendition } from './rendition';
import type { PlayerRules } from './rules';
import type { createStorageWatch } from './storageWatch';

export function followLoading(video: HTMLVideoElement, on: ListenToVideo, player: {
  rendition: ReturnType<typeof createRendition>;
  watch: ReturnType<typeof createStorageWatch>;
  file: ReturnType<typeof createFileSwitch>;
  rules: PlayerRules;
  resumeAt: () => number | undefined;
}) {
  const { rendition, watch, file, rules } = player;
  let fileReady = video.readyState >= 1; // of the file asked now

  const onMetadata = () => {
    rendition.metadataRead(); fileReady = true;
    watch.startOver();
    rendition.wayArrived();
    if (file.arrived()) return;
    const resumeAt = player.resumeAt() ?? 0;
    if (resumeAt > 0 && resumeAt < video.duration) video.currentTime = resumeAt;
    if (rules.fixedSpeed) video.playbackRate = 1;
    // The viewer pressed play while the file was still being asked: the start is over, and from here on it is the
    // wait for data that is watched (the browser does not say "waiting" a second time for the same wait).
    if (watch.waiting() && !video.paused) watch.watchWaiting();
  };
  on('loadedmetadata', onMetadata);
  if (video.readyState >= 1) onMetadata(); // metadata may have arrived before we attached
  on('loadstart', () => { fileReady = false; watch.watchStart(); });
  // the browser chose not to load yet (no preload, a phone saving data): that is not the storage failing
  on('suspend', () => { if (!fileReady) watch.startOver(); });
  // ...and the file is asked when the viewer plays
  on('play', () => { if (!fileReady && !watch.starting()) watch.watchStart(); });
  on('stalled', () => {
    if (!fileReady || !rendition.guarding()) return;
    watch.stalled();
  });
  on('progress', () => { watch.progressed(); });
  on('waiting', () => { watch.ranDry(); });
}
