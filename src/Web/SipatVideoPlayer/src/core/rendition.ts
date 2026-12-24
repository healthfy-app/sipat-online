// Which file of the video is played and by which way it comes, and the changes of one for the other under the viewer.

import type { AttachOptions } from './attachTypes';
import { PROBE_FRESH_MS, checkStorage, foreignOrigin, holdServer, liftServerHold, readServerHold, storageReachable, type Delivery, type FallbackReason } from './delivery';
import type { PlayerEvent, SaveReason } from './events';
import type { createFileSwitch } from './fileSwitch';
import { rememberLighter } from './lighter';
import type { QualityLabel, QualityTracker } from './quality';
import { addressOf, availableQualities, createDowngradeWatch, lighterForServer, lowerQuality, sourceFor, startedThroughServer, type SourceQuality } from './sources';
import type { createStorageWatch } from './storageWatch';

export function createRendition(video: HTMLVideoElement, player: {
  options: AttachOptions;
  file: ReturnType<typeof createFileSwitch>;
  positionS: () => number;
  emit: (event: PlayerEvent) => unknown;
  requestSave: (reason: SaveReason) => Promise<boolean>;
  detached: () => boolean;
  /** The meter and the watch of the storage come after this one, and both ask it things: they are read when needed. */
  tracker: () => QualityTracker;
  watch: () => ReturnType<typeof createStorageWatch>;
}) {
  const { options, file, positionS, emit } = player;
  let currentQuality: QualityLabel = options.quality ?? 'single';
  const downgrade = createDowngradeWatch({ bottom: availableQualities(options.sources ?? []).at(-1) });

  const sourceOf = (label: QualityLabel) => sourceFor(options.sources ?? [], label);

  // ---- Which way the file comes (see delivery.ts).
  let delivery: Delivery = startedThroughServer(video, sourceOf(currentQuality)) ? 'server' : 'storage';
  // Each way is tried once per player: when both failed the error is the video's, and it is shown.
  const tried = new Set<Delivery>([delivery]);
  // The way the tab should remember once the file it was changed to really arrives.
  let arriving: { delivery: Delivery; reason: FallbackReason } | null = null;
  let metadataSeen = video.readyState >= 1; // of any file: before it there is no position to keep

  const canReroute = (to: Delivery) => !player.detached() && delivery !== to && !tried.has(to) && !!sourceOf(currentQuality)?.fallback;

  /** The version to step down to by itself, or null: nothing lighter, or the viewer chose this one. */
  const nextDown = () => options.preference?.() === 'auto' && currentQuality !== 'single' ? lowerQuality(options.sources ?? [], currentQuality) : null;

  function switchTo(quality: SourceQuality, automatic: boolean) {
    if (player.detached() || quality === currentQuality) return;
    const target = options.sources?.find(source => source.quality === quality);
    if (!target) return;
    if (automatic) rememberLighter(quality); // the next videos of this tab start here
    // takes the range up to here before the file changes
    file.begin(() => ({ position: positionS(), resume: !video.paused }), () => { void player.requestSave('pause'); });
    player.tracker().setQuality(quality);
    currentQuality = quality;
    video.src = addressOf(target, delivery);
    emit({ type: 'qualityChange', quality, automatic });
  }

  /**
   * Asks the same file by the other way, from the same point, playing if it was playing. Nothing is shown
   * to the viewer: it is the mechanism of a quality change, with the quality kept.
   */
  function reroute(to: Delivery, reason: FallbackReason): boolean {
    if (!canReroute(to)) return false;
    // through our server a lighter version takes the place of this one, in this same change of file (see lighterForServer)
    const slow = reason !== 'error' && storageReachable() === true;
    const lighter = to === 'server' && currentQuality !== 'single'
      ? lighterForServer(options.sources ?? [], currentQuality, options.preference?.() ?? 'auto', slow)
      : null;
    const steppedTo = lighter && sourceOf(lighter)?.fallback ? lighter : null;
    if (steppedTo) currentQuality = steppedTo;
    if (steppedTo && slow) rememberLighter(steppedTo);
    const source = sourceOf(currentQuality)!;
    player.watch().reset();
    file.begin(
      // before any file arrived there is no position to keep: the video starts where it would have started
      () => ({ position: metadataSeen ? positionS() : options.resumeAt ?? 0, resume: !video.paused }),
      // takes the range up to here before the file changes
      () => { if (metadataSeen) void player.requestSave('pause'); },
    );
    delivery = to;
    tried.add(to);
    arriving = { delivery: to, reason };
    // the way first: it is what counts the stop that led here, which a change of quality alone would put aside
    player.tracker().setDelivery(to, to === 'server' ? reason : null);
    if (steppedTo) player.tracker().setQuality(steppedTo);
    video.src = addressOf(source, to);
    if (steppedTo) emit({ type: 'qualityChange', quality: steppedTo, automatic: true });
    emit({ type: 'delivery', delivery: to, reason });
    return true;
  }

  /** Asks the same file again after an error, from the point where it stopped. */
  function askAgain() {
    if (player.detached()) return;
    tried.clear();
    tried.add(delivery);
    player.watch().reset();
    file.begin(
      () => ({ position: metadataSeen ? positionS() : options.resumeAt ?? 0, resume: !video.paused }),
      () => { if (metadataSeen) void player.requestSave('pause'); },
    );
    video.load();
  }

  return {
    switchTo,
    reroute,
    askAgain,
    nextDown,
    delivery: () => delivery,
    /** The address the storage is asked for now. */
    source: () => sourceOf(currentQuality)?.src,
    /** What the quality meter starts from. */
    measured: () => ({ quality: currentQuality, delivery, fallbackReason: delivery === 'server' ? readServerHold()?.reason ?? 'probe' : null }),
    /** The other way, when it can still be tried for this file. */
    otherWay(): Delivery | null {
      const other: Delivery = delivery === 'storage' ? 'server' : 'storage';
      return canReroute(other) ? other : null;
    },
    /** True while the file comes from the storage and the server was not needed yet: the only time it is watched. */
    guarding: () => delivery === 'storage' && canReroute('server'),
    /** A stall that counted: enough of them step down to a lighter version. */
    stalled() {
      const lower = nextDown();
      if (lower && currentQuality !== 'single' && downgrade.recordStall(performance.now(), currentQuality)) switchTo(lower, true);
    },
    /** A file said its length: from here on there is a position to keep. */
    metadataRead() { metadataSeen = true; },
    wayArrived() {
      if (!arriving) return;
      // The file came by the way it was changed to: the next videos of this tab start there.
      const { delivery: way, reason } = arriving;
      arriving = null;
      if (way === 'storage') liftServerHold();
      else {
        // A storage out of reach is held by the check itself, which also frees the tab once it answers again.
        // One that answers the check and still did not deliver the video is left alone for a good while.
        const checking = checkStorage(PROBE_FRESH_MS, foreignOrigin(sourceOf(currentQuality)?.src));
        if (!checking) holdServer(reason);
        else void checking.then(reachable => { if (reachable) holdServer(reason); });
      }
    },
  };
}
