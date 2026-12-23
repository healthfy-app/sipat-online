// The change of file under the viewer: another version, or the same one by the other way, going on from the same point.

/** While another file loads, currentTime is 0 and the browser fires events that mean nothing to the viewer. */
export interface Switching { position: number; resume: boolean; seeking: boolean; timer: ReturnType<typeof setTimeout> | null }

export function createFileSwitch(video: HTMLVideoElement, options: {
  fixedSpeed: () => boolean | undefined;
  /** The new file is at the viewer's point. */
  onFinished: (position: number) => void;
}) {
  let switching: Switching | null = null;

  function finish(started: Switching) {
    if (switching !== started) return;
    if (started.timer !== null) clearTimeout(started.timer);
    switching = null;
    options.onFinished(started.position);
    if (started.resume) void video.play()?.catch(() => undefined);
  }

  return {
    current: () => switching,
    /** A file is about to be asked. `before` runs only when no change was already on its way. */
    begin(from: () => { position: number; resume: boolean }, before: () => void) {
      const started = switching ?? { ...from(), seeking: false, timer: null };
      if (!switching) before();
      if (started.timer !== null) clearTimeout(started.timer);
      started.seeking = false; started.timer = null;
      switching = started;
    },
    /** The new file said its length: it goes to where the viewer was. False: no change was on its way. */
    arrived(): boolean {
      if (!switching) return false;
      const started = switching;
      if (options.fixedSpeed()) video.playbackRate = 1;
      if (started.position > 0 && started.position < video.duration) {
        started.seeking = true;
        // some browsers never report the seek: do not stay in the switch forever
        started.timer = setTimeout(() => finish(started), 3000);
        video.currentTime = started.position;
      } else finish(started);
      return true;
    },
    seeked() { if (switching?.seeking) finish(switching); },
    dispose() { if (switching?.timer) clearTimeout(switching.timer); },
  };
}
