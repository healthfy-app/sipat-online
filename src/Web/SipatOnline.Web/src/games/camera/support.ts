import type { TrackerKind } from './readings';

/** What the first game with each one downloads, compressed, in whole megabytes; the device keeps it afterwards. */
export const cameraDownload: Record<TrackerKind, number> = { face: 6, hand: 8 };

/** The pictures are read on a canvas of their own, away from the page: an iPhone has it from iOS 17 on. */
const drawsAway = () => typeof OffscreenCanvas !== 'undefined' && !!new OffscreenCanvas(1, 1).getContext('webgl2');

let ready: boolean | undefined;
/** Whether this browser can play with the camera; where it cannot, the camera is not offered. */
export function cameraReady() {
  ready ??= typeof window !== 'undefined' && window.isSecureContext && !!navigator.mediaDevices?.getUserMedia
    && typeof Worker !== 'undefined' && typeof WebAssembly !== 'undefined' && typeof createImageBitmap === 'function' && drawsAway();
  return ready;
}
