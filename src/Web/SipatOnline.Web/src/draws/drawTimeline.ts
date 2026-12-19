import type { DrawFace } from '@/api';

/**
 * The show of the winners, as a line of time every screen reads from the same instant: each winner has a turn of the
 * same length (the faces pass, then the winner stays), one after the other. Where a turn stands depends only on how long
 * ago the show started, so a screen that arrives late is at the same point as the others.
 */

/** How long a turn lasts, in milliseconds: the faces passing, then the winner on the screen. More winners, shorter turns. */
export function pace(winners: number): { spin: number; hold: number } {
  if (winners <= 3) return { spin: 6000, hold: 8000 };
  if (winners <= 6) return { spin: 5000, hold: 6500 };
  if (winners <= 12) return { spin: 4000, hold: 5000 };
  return { spin: 3000, hold: 4000 };
}

/** The faces that pass in a turn before its winner. */
export const STEPS = 30;
/** The first face gives way this soon; each one after stays longer. */
const QUICKEST_MS = 55;

const cube = (step: number) => ((step + 1) / STEPS) ** 3;
const cubes = Array.from({ length: STEPS }, (_, step) => cube(step)).reduce((sum, part) => sum + part, 0);

/** When each face gives way to the next, in milliseconds from the turn's start: quick, then slower and slower, until the winner. */
export function stepEnds(spin: number): number[] {
  const grow = Math.max(0, spin - STEPS * QUICKEST_MS) / cubes;
  let at = 0;
  return Array.from({ length: STEPS }, (_, step) => (at += QUICKEST_MS + grow * cube(step)));
}

/**
 * Where the show stands: before it starts (with what is left, in milliseconds), in a winner's turn (`step`: the face
 * passing, or null once the winner is on), or over.
 */
export type Moment = { kind: 'before'; left: number } | { kind: 'turn'; turn: number; step: number | null } | { kind: 'over' };

export function momentAt(elapsed: number, winners: number): Moment {
  if (elapsed < 0) return { kind: 'before', left: -elapsed };
  const { spin, hold } = pace(winners);
  const turn = Math.floor(elapsed / (spin + hold));
  if (turn >= winners) return { kind: 'over' };
  const within = elapsed - turn * (spin + hold);
  if (within >= spin) return { kind: 'turn', turn, step: null };
  const ends = stepEnds(spin);
  const step = ends.findIndex(end => within < end);
  return { kind: 'turn', turn, step: step < 0 ? null : step };
}

export const sameMoment = (a: Moment, b: Moment): boolean =>
  a.kind === b.kind && (a.kind !== 'turn' || (b.kind === 'turn' && a.turn === b.turn && a.step === b.step))
  // before the show only the whole seconds left are shown
  && (a.kind !== 'before' || (b.kind === 'before' && Math.ceil(a.left / 1000) === Math.ceil(b.left / 1000)));

/** How long the whole show takes, in milliseconds. */
export const showLength = (winners: number): number => winners * (pace(winners).spin + pace(winners).hold);

/** A number from a text, always the same for the same text (FNV-1a). */
export function seedOf(text: string): number {
  let hash = 0x811c9dc5;
  for (let at = 0; at < text.length; at += 1) {
    hash ^= text.charCodeAt(at);
    hash = Math.imul(hash, 0x01000193);
  }
  return hash >>> 0;
}

/** Numbers that look drawn but come out the same for the same seed (mulberry32). */
function dice(seed: number): () => number {
  let state = seed;
  return () => {
    state = (state + 0x6d2b79f5) | 0;
    let mixed = Math.imul(state ^ (state >>> 15), 1 | state);
    mixed = (mixed + Math.imul(mixed ^ (mixed >>> 7), 61 | mixed)) ^ mixed;
    return ((mixed ^ (mixed >>> 14)) >>> 0) / 4_294_967_296;
  };
}

/**
 * The faces that pass in a turn before its winner: the others of the urn, in an order taken from the draw and the turn,
 * so every screen passes the same faces at the same time. None when the urn is too small for faces to pass.
 */
export function reelOf(drawId: string, turn: number, faces: DrawFace[], winnerId: string): DrawFace[] {
  const others = faces.filter(face => face.personId !== winnerId);
  if (others.length < 2) return [];
  const roll = dice(seedOf(`${drawId}:${turn}`));
  const mixed = others.map(face => ({ face, key: roll() })).sort((a, b) => a.key - b.key).map(item => item.face);
  return Array.from({ length: STEPS }, (_, step) => mixed[step % mixed.length]);
}

/** What is left until a moment, in the parts a countdown shows. */
export interface TimeLeft { total: number; days: number; hours: number; minutes: number; seconds: number }

/** The whole seconds from the server's second to the moment, never below zero, in days, hours, minutes and seconds. */
export function timeLeft(at: number, second: number): TimeLeft {
  const total = Math.max(0, Math.ceil(at / 1000) - second);
  return { total, days: Math.floor(total / 86_400), hours: Math.floor(total / 3600) % 24, minutes: Math.floor(total / 60) % 60, seconds: total % 60 };
}
