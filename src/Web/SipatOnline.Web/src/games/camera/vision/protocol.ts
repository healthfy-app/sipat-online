import type { CameraReading, TrackerKind } from '../readings';

/** What the page asks of the worker that looks at the pictures, and what it hears back. */
export type VisionAsk =
  | { type: 'load'; kind: TrackerKind; loader: string; wasm: string; model: string; bytes: number }
  | { type: 'look'; picture: ImageBitmap; at: number };

export type VisionTell =
  | { type: 'progress'; share: number }
  | { type: 'ready' }
  | { type: 'seen'; reading: CameraReading | null }
  | { type: 'failed'; reason: string };
