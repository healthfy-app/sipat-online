import { FaceLandmarker, HandLandmarker } from '@mediapipe/tasks-vision';
import type { CameraReading } from '../readings';
import type { VisionAsk, VisionTell } from './protocol';
import { readFace, readHand } from './read';

/**
 * Looks at the pictures away from the page, so the game never waits for it. It gets the addresses from the page, keeps
 * no picture after reading it and talks to nobody but the page.
 */
const page = self as unknown as { postMessage(message: VisionTell): void; onmessage: ((event: MessageEvent<VisionAsk>) => void) | null };
let look: ((picture: ImageBitmap, at: number) => CameraReading | null) | null = null;

async function download(url: string, onBytes: (count: number) => void): Promise<Uint8Array<ArrayBuffer>> {
  const response = await fetch(url);
  if (!response.ok || !response.body) throw new Error(`${response.status} ${url}`);
  const parts: Uint8Array[] = [];
  const reader = response.body.getReader();
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    parts.push(value); onBytes(value.length);
  }
  const whole = new Uint8Array(parts.reduce((size, part) => size + part.length, 0));
  let at = 0;
  for (const part of parts) { whole.set(part, at); at += part.length; }
  return whole;
}

async function load(ask: Extract<VisionAsk, { type: 'load' }>): Promise<typeof look> {
  let loaded = 0;
  const onBytes = (count: number) => { loaded += count; page.postMessage({ type: 'progress', share: Math.min(1, loaded / ask.bytes) }); };
  const [wasm, model] = await Promise.all([download(ask.wasm, onBytes), download(ask.model, onBytes)]);
  const files = { wasmLoaderPath: ask.loader, wasmBinaryPath: URL.createObjectURL(new Blob([wasm], { type: 'application/wasm' })) };
  // on the processor: the published times are even with the graphics chip for these models, and phones stay cooler
  // the canvas is given: by itself the library asks the page for one on some iPhones, and here there is no page
  const options = { baseOptions: { modelAssetBuffer: model, delegate: 'CPU' as const }, runningMode: 'VIDEO' as const, canvas: new OffscreenCanvas(1, 1) };
  if (ask.kind === 'hand') {
    const hands = await HandLandmarker.createFromOptions(files, { ...options, numHands: 1 });
    return (picture, at) => readHand(hands.detectForVideo(picture, at).landmarks[0], picture.width / picture.height);
  }
  const faces = await FaceLandmarker.createFromOptions(files, { ...options, numFaces: 1 });
  return (picture, at) => readFace(faces.detectForVideo(picture, at).faceLandmarks[0], picture.width / picture.height);
}

const failed = (failure: unknown) => page.postMessage({ type: 'failed', reason: failure instanceof Error ? failure.message : String(failure) });

page.onmessage = event => {
  const ask = event.data;
  if (ask.type === 'load') { load(ask).then(ready => { look = ready; page.postMessage({ type: 'ready' }); }).catch(failed); return; }
  try { page.postMessage({ type: 'seen', reading: look?.(ask.picture, ask.at) ?? null }); }
  catch (failure) { failed(failure); }
  finally { ask.picture.close(); }
};
