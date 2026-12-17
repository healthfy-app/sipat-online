import { useEffect, useState } from 'react';
import { listMyDraws, type MyDraw } from '@/api';

// the welcome card and a training's page both ask; one answer serves both while the person moves between them
let asked: { at: number; answer: Promise<MyDraw[]> } | null = null;
const FRESH_MS = 60_000;

/** The draws of the participant's trainings; empty where the company has the draw off or nothing was drawn yet. */
export function useMyDraws(enabled = true): MyDraw[] {
  const [draws, setDraws] = useState<MyDraw[]>([]);
  useEffect(() => {
    if (!enabled) return;
    let current = true;
    if (!asked || Date.now() - asked.at > FRESH_MS) asked = { at: Date.now(), answer: Promise.resolve().then(() => listMyDraws()).catch((): MyDraw[] => []) };
    void asked.answer.then(answer => { if (current) setDraws(answer); });
    return () => { current = false; };
  }, [enabled]);
  return draws;
}

/** The draw to show first: a result just out, then one the person is in, then any. */
export function mainDraw(draws: MyDraw[]): MyDraw | null {
  return draws.find(draw => draw.stage === 'Published' && draw.won)
    ?? draws.find(draw => draw.stage === 'Published')
    ?? draws.find(draw => draw.inUrn)
    ?? draws[0] ?? null;
}

const seenKey = (draw: MyDraw) => `sipat:draw-seen:${draw.sipatEventId}:${draw.publishedAt ?? ''}`;
/** Whether the person already saw this published result (it opens by itself only once). */
export function resultSeen(draw: MyDraw): boolean {
  try { return localStorage.getItem(seenKey(draw)) === '1'; } catch { return true; }
}
export function markResultSeen(draw: MyDraw) {
  try { localStorage.setItem(seenKey(draw), '1'); } catch { /* no storage: it may open again next time */ }
}
