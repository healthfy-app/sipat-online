import loader from '@mediapipe/tasks-vision/vision_wasm_module_internal.js?url';
import wasm from '@mediapipe/tasks-vision/vision_wasm_module_internal.wasm?url';
import type { TrackerKind } from '../readings';
import face from '../models/face.task?url';
import hand from '../models/hand.task?url';

/** The files of the vision, served by the platform itself. `bytes` is the size once unpacked, for the progress shown. */
export const engine = { loader, wasm, bytes: 11_153_641 };
export const models: Record<TrackerKind, { url: string; bytes: number }> = {
  face: { url: face, bytes: 3_758_596 },
  hand: { url: hand, bytes: 7_819_105 },
};
