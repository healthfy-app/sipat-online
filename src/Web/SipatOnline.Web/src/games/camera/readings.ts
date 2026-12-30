import type { Point } from '../gameKit';

export interface FaceReading {
  kind: 'face';
  /** The head leaning to the person's right (positive) or left, in radians. */
  tilt: number;
}

export interface HandReading {
  kind: 'hand';
  /** The middle of the index finger, steadier than its tip, in the picture as the person sees it: 0,0 is the top left and 1,1 the bottom right. */
  finger: Point;
  /** How many fingers are up. The thumb only counts in an open hand: who shows two often leaves it out. */
  up: number;
}

export type CameraReading = FaceReading | HandReading;
export type TrackerKind = CameraReading['kind'];

/** An open camera with what is seen through it. Nobody in the picture is a null reading, never an error. */
export interface CameraSession {
  kind: TrackerKind;
  video: HTMLVideoElement;
  /** Milliseconds since somebody was last seen. */
  missing(): number;
  subscribe(listener: (reading: CameraReading | null, now: number) => void): () => void;
  /** Turns the camera off and lets go of the vision. */
  close(): void;
}
