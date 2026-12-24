import { useCallback, useEffect, useRef, useState } from 'react';
import type { GameDifficulty } from '@/api';

export type GameOutcome = 'completed' | 'skipped';

/** How one question was answered: its place in the game, whether it was right, and the alternative chosen. */
export interface GameAnswer { index: number; correct: boolean; chosen?: number | null }

export interface GameResult {
  score: number;
  stars: 1 | 2 | 3;
  hits: number;
  misses: number;
  seconds: number;
  /** Each question as it was answered, in the games that ask questions. */
  answers?: GameAnswer[];
}

/** Each game reports this when the player finishes the board. */
export type FinishGame = (result: Omit<GameResult, 'seconds'>) => void;

/** Motion is off when the user asks for it, and when the browser cannot tell (tests, old engines). */
export function prefersReducedMotion() {
  if (typeof window === 'undefined' || !window.matchMedia) return true;
  return window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

export function shuffled(size: number) {
  const values = Array.from({ length: size }, (_, index) => index);
  for (let index = values.length - 1; index > 0; index--) {
    const target = Math.floor(Math.random() * (index + 1));
    [values[index], values[target]] = [values[target], values[index]];
  }
  if (size > 1 && values.every((value, index) => value === index)) values.push(values.shift()!);
  return values;
}

/** Accuracy-based stars: finishing always earns at least one. */
const starBars: Record<GameDifficulty, [three: number, two: number]> = { Easy: [0.75, 0.4], Medium: [0.9, 0.6], Hard: [1, 0.8] };
export function starsFor(hits: number, misses: number, level: GameDifficulty = 'Medium'): 1 | 2 | 3 {
  const total = hits + misses;
  const accuracy = total === 0 ? 1 : hits / total;
  const [three, two] = starBars[level];
  if (accuracy >= three) return 3;
  if (accuracy >= two) return 2;
  return 1;
}

interface ScoreState { score: number; streak: number; hits: number; misses: number; lastGain: number; gainId: number }

/**
 * Points with a combo: every hit in a row multiplies the base (x1, x2, x3 at most).
 * A miss only resets the combo (not at the easy level); points are never taken away. A harder level is worth more.
 * The server refuses more points than these rules can give (GameScoreCeiling): changing the combo or the level points
 * means changing the server's ceiling too. tests/shared/game-points.json holds the perfect score of each kind of game.
 */
const levelPoints: Record<GameDifficulty, number> = { Easy: 0.75, Medium: 1, Hard: 1.5 };
export function useGameScore(level: GameDifficulty = 'Medium') {
  const [state, setState] = useState<ScoreState>({ score: 0, streak: 0, hits: 0, misses: 0, lastGain: 0, gainId: 0 });
  const ref = useRef(state);
  ref.current = state;
  const hit = useCallback((base = 100) => {
    const current = ref.current;
    const streak = current.streak + 1;
    const gain = Math.round(base * Math.min(streak, 3) * levelPoints[level]);
    const next = { score: current.score + gain, streak, hits: current.hits + 1, misses: current.misses, lastGain: gain, gainId: current.gainId + 1 };
    ref.current = next; setState(next);
    return next;
  }, [level]);
  const miss = useCallback(() => {
    const current = ref.current;
    const next = { ...current, streak: level === 'Easy' ? current.streak : 0, misses: current.misses + 1, lastGain: 0 };
    ref.current = next; setState(next);
    return next;
  }, [level]);
  const bonus = useCallback((points: number) => {
    const current = ref.current;
    const next = { ...current, score: current.score + points, lastGain: current.lastGain + points };
    ref.current = next; setState(next);
    return next;
  }, []);
  return { ...state, multiplier: Math.min(Math.max(state.streak, 1), 3), hit, miss, bonus, current: () => ref.current };
}

/** Whole seconds since the clock started; stops while `running` is false. */
export function useElapsedSeconds(running: boolean) {
  const [seconds, setSeconds] = useState(0);
  useEffect(() => {
    if (!running) return;
    const timer = window.setInterval(() => setSeconds(value => value + 1), 1000);
    return () => window.clearInterval(timer);
  }, [running]);
  return seconds;
}

export function formatSeconds(total: number) {
  const minutes = Math.floor(total / 60);
  const seconds = total % 60;
  return `${minutes}:${String(seconds).padStart(2, '0')}`;
}

/** How far into the board the participant is, for the bar over it. */
export interface HudProgress { done: number; total: number; label: string }
