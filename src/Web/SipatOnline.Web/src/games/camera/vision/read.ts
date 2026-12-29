import type { Point } from '../../gameKit';
import type { FaceReading, HandReading } from '../readings';

/** The outer corner of the person's right eye and of the left one, in the points of a face. */
const rightEye = 33;
const leftEye = 263;
/** The tip of each finger and the joint below it, in the 21 points of a hand (0 is the wrist); the thumb is told apart. */
const fingers = [[8, 6], [12, 10], [16, 14], [20, 18]] as const;

/** `aspect` is the picture's width over its height: the points come as shares of each, and a length needs both alike. */
export function readFace(points: Point[] | undefined, aspect: number): FaceReading | null {
  const right = points?.[rightEye];
  const left = points?.[leftEye];
  // the camera's picture is not a mirror: the person's right eye is on the left of it, and leaning to the right lowers it
  return right && left ? { kind: 'face', tilt: Math.atan2(right.y - left.y, (left.x - right.x) * aspect) } : null;
}

export function readHand(points: Point[] | undefined, aspect: number): HandReading | null {
  if (!points || points.length < 21) return null;
  const span = (one: number, other: number) => Math.hypot((points[one].x - points[other].x) * aspect, points[one].y - points[other].y);
  const reaches = (tip: number, joint: number, from: number) => span(tip, from) > span(joint, from) * 1.12;
  const up = fingers.filter(([tip, joint]) => reaches(tip, joint, 0)).length;
  // the thumb folds across the palm: it is out when its tip is farther from the little finger's base than its own joint is
  const thumb = reaches(4, 3, 17);
  return { kind: 'hand', finger: { x: 1 - points[6].x, y: points[6].y }, up: up === 4 && thumb ? 5 : up };
}
