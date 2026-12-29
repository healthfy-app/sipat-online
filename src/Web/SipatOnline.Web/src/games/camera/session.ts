import type { CameraReading, CameraSession, TrackerKind } from './readings';
import type { VisionAsk, VisionTell } from './vision/protocol';

/** Why a camera did not open, in the terms of what the person can do about it. */
export type CameraTrouble = 'denied' | 'missing' | 'busy' | 'failed';
export class CameraError extends Error {
  constructor(readonly trouble: CameraTrouble, reason?: string) { super(reason ?? trouble); }
}
/** The browser's name for each of them. */
const troubleOf: Record<string, CameraTrouble> = {
  NotAllowedError: 'denied', SecurityError: 'denied', NotFoundError: 'missing', OverconstrainedError: 'missing', NotReadableError: 'busy', AbortError: 'busy',
};

const corners = new WeakMap<HTMLVideoElement, HTMLElement>();
/** Puts the picture in `place`, or back in its corner. A video that changes place stops by itself, so it is started again. */
export function placeVideo(video: HTMLVideoElement, place: HTMLElement | null) {
  const target = place ?? corners.get(video);
  if (!target?.isConnected || !video.srcObject) { video.remove(); return; }
  target.prepend(video);
  void video.play().catch(() => undefined);
}

async function openVideo() {
  let stream: MediaStream;
  try {
    stream = await navigator.mediaDevices.getUserMedia({ audio: false, video: { facingMode: 'user', width: { ideal: 640 }, height: { ideal: 480 }, frameRate: { ideal: 30 } } });
  } catch (failure) {
    const name = (failure as { name?: string } | null)?.name ?? '';
    throw new CameraError(troubleOf[name] ?? 'failed', name);
  }
  const video = document.createElement('video');
  video.muted = true; video.playsInline = true; video.autoplay = true; video.srcObject = stream;
  // out of the page some browsers stop drawing a video: while no game shows it, it waits in a corner nobody sees
  const corner = document.createElement('div');
  corner.className = 'pointer-events-none fixed bottom-0 left-0 size-0.5 overflow-hidden opacity-0';
  corner.append(video); document.body.append(corner);
  corners.set(video, corner);
  // a phone stops the picture while another app is in front
  const wake = () => { if (!document.hidden) void video.play().catch(() => undefined); };
  document.addEventListener('visibilitychange', wake);
  const stop = () => {
    document.removeEventListener('visibilitychange', wake);
    stream.getTracks().forEach(track => track.stop()); video.srcObject = null; video.remove(); corner.remove();
  };
  try { await video.play(); } catch (failure) { stop(); throw new CameraError('failed', String(failure)); }
  return { video, stop };
}

/** Calls back at each new picture of the video (at each frame of the screen, where the browser cannot tell). */
function onPictures(video: HTMLVideoElement, look: () => void) {
  let handle = 0;
  let going = true;
  const byVideo = typeof video.requestVideoFrameCallback === 'function';
  const next = () => {
    if (!going) return;
    if (video.readyState >= 2) look();
    handle = byVideo ? video.requestVideoFrameCallback(next) : requestAnimationFrame(next);
  };
  next();
  return () => { going = false; if (byVideo) video.cancelVideoFrameCallback(handle); else cancelAnimationFrame(handle); };
}

/** The longest side of the picture handed to the vision: more would only cost time. */
const longest = 480;

/** Starts what looks at the pictures, in a worker of its own, and waits until it can see. */
async function openVision(kind: TrackerKind, onProgress: (share: number) => void, signal: AbortSignal) {
  const { engine, models } = await import('./vision/assets');
  const worker = new Worker(new URL('./vision/worker.ts', import.meta.url), { type: 'module', name: 'sipat-games-vision' });
  const absolute = (url: string) => new URL(url, document.baseURI).href;
  await new Promise<void>((resolve, reject) => {
    const give = (reason: string) => { worker.terminate(); reject(new CameraError('failed', reason)); };
    const abandon = () => give('aborted');
    if (signal.aborted) { abandon(); return; }
    signal.addEventListener('abort', abandon, { once: true });
    worker.onerror = event => give(event.message || 'worker');
    worker.onmessage = ({ data: told }: MessageEvent<VisionTell>) => {
      if (told.type === 'progress') onProgress(told.share);
      // from here on the worker belongs to the session: only closing it ends it
      else if (told.type === 'ready') { signal.removeEventListener('abort', abandon); resolve(); }
      else if (told.type === 'failed') give(told.reason);
    };
    const model = models[kind];
    const ask: VisionAsk = { type: 'load', kind, loader: absolute(engine.loader), wasm: absolute(engine.wasm), model: absolute(model.url), bytes: engine.bytes + model.bytes };
    worker.postMessage(ask);
  });
  return worker;
}

/** Hands each picture of the video to the worker, one at a time: a slow device skips pictures instead of falling behind. */
function watch(worker: Worker, video: HTMLVideoElement, publish: (reading: CameraReading | null) => void) {
  let busy = false;
  worker.onmessage = ({ data: told }: MessageEvent<VisionTell>) => {
    busy = false;
    // a picture it could not read is one more in which nobody was seen
    publish(told.type === 'seen' ? told.reading : null);
  };
  const stop = onPictures(video, () => {
    if (busy) return;
    busy = true;
    const scale = Math.min(1, longest / Math.max(video.videoWidth, video.videoHeight));
    createImageBitmap(video, { resizeWidth: Math.round(video.videoWidth * scale), resizeHeight: Math.round(video.videoHeight * scale) })
      .then(picture => worker.postMessage({ type: 'look', picture, at: performance.now() } satisfies VisionAsk, [picture]))
      .catch(() => { busy = false; });
  });
  return () => { stop(); worker.terminate(); };
}

/**
 * Opens the camera and what looks through it. `onOpened` tells that the person allowed it, `onProgress` the share
 * downloaded; `signal` gives up on the way.
 */
export async function openCamera(kind: TrackerKind, { onOpened, onProgress, signal }: { onOpened: () => void; onProgress: (share: number) => void; signal: AbortSignal }): Promise<CameraSession> {
  const { video, stop } = await openVideo();
  const listeners = new Set<(reading: CameraReading | null, now: number) => void>();
  const cleanups = [stop];
  const close = () => { cleanups.splice(0).forEach(clean => clean()); listeners.clear(); };
  let seen = performance.now();
  try {
    if (signal.aborted) throw new CameraError('failed', 'aborted');
    onOpened();
    const worker = await openVision(kind, onProgress, signal);
    cleanups.push(watch(worker, video, reading => {
      const now = performance.now();
      if (reading) seen = now;
      listeners.forEach(listener => listener(reading, now));
    }));
  } catch (failure) { close(); throw failure; }
  return {
    kind, video, close,
    missing: () => performance.now() - seen,
    subscribe(listener) { listeners.add(listener); return () => { listeners.delete(listener); }; },
  };
}
