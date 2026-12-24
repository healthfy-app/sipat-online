import { useEffect, useState } from 'react';
import { listMyDraws, type MyDraw } from '@/api';
import { keptAnswer } from '@/lib/keptAnswer';

// the welcome card and a training's page both ask; one answer serves both while the person moves between them. It is
// kept by person: a shared phone signs one out and another in without reloading the page
const kept = keptAnswer(() => Promise.resolve().then(() => listMyDraws()));

/** The draws of the participant's trainings; empty where the company has the draw off or nothing was drawn yet. */
export function useMyDraws(participantId?: string, enabled = true): MyDraw[] {
  const [draws, setDraws] = useState<MyDraw[]>([]);
  useEffect(() => {
    if (!enabled) return;
    let current = true;
    kept.ask(participantId).then(answer => { if (current) setDraws(answer); }, () => { if (current) setDraws([]); });
    return () => { current = false; };
  }, [participantId, enabled]);
  return draws;
}

const recent = (draw: MyDraw) => draw.stage === 'Published' && !!draw.publishedAt && Date.now() - new Date(draw.publishedAt).getTime() < 3 * 86_400_000;
const nextUp = (draws: MyDraw[]) => draws.filter(draw => draw.stage !== 'Published' && draw.scheduledAt && new Date(draw.scheduledAt).getTime() > Date.now())
  .sort((a, b) => a.scheduledAt!.localeCompare(b.scheduledAt!))[0];

/** The draw to show first: a result out in the last days (one the person won first), then the next one set ahead, then one the person is in, then any. */
export function mainDraw(draws: MyDraw[]): MyDraw | null {
  return draws.find(draw => recent(draw) && draw.won)
    ?? draws.find(recent)
    ?? nextUp(draws)
    ?? draws.find(draw => draw.stage === 'Published' && draw.won)
    ?? draws.find(draw => draw.stage === 'Published')
    ?? draws.find(draw => draw.inUrn)
    ?? draws[0] ?? null;
}

const seenKey = (draw: MyDraw) => `sipat:draw-seen:${draw.drawId ?? draw.sipatEventId}:${draw.publishedAt ?? ''}`;
const shownKey = (drawId: string) => `sipat:draw-shown:${drawId}`;
/** Whether the person already saw this published result, here or on the draw's own screen (it opens by itself only once). */
export function resultSeen(draw: MyDraw): boolean {
  try { return localStorage.getItem(seenKey(draw)) === '1' || (!!draw.drawId && localStorage.getItem(shownKey(draw.drawId)) === '1'); } catch { return true; }
}
/** The draw's own screen showed its winners: the result does not open by itself afterwards, and the draws are asked again. */
export function markDrawShown(drawId: string) {
  kept.forget();
  try { localStorage.setItem(shownKey(drawId), '1'); } catch { /* no storage: it may open once more */ }
}
export function markResultSeen(draw: MyDraw) {
  try { localStorage.setItem(seenKey(draw), '1'); } catch { /* no storage: it may open again next time */ }
}
