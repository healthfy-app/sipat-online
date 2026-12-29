import { useEffect, useRef, useState, type PointerEvent } from 'react';
import { ArrowUp, Scissors } from 'lucide-react';
import type { GameDifficulty } from '@/api';
import { cn } from '@/lib/utils';
import { AnswerClock, levelOf, useAnswerClock } from '../difficulty';
import { resultOf, shuffled, type BoardProps, type GameAnswer, type Point } from '../gameKit';
import { GameMessage } from '../GameMessage';
import { missedCards } from '../missedCards';
import { NextButton, secondsToRead } from '../NextButton';
import { play } from '../sound';
import { footButton, stageButton } from '../stageLooks';
import { CutCard, type CardFate } from './CutCard';
import { halvesOf, type Halves } from './cutting';
import { HandInAir } from './HandInAir';
import { useBlade } from './useBlade';

/** How long a card stays in the air: some seconds to decide, and a little for each word to be read. */
const reading: Record<GameDifficulty, { decide: number; word: number }> = { Easy: { decide: 5, word: 0.6 }, Medium: { decide: 3.5, word: 0.42 }, Hard: { decide: 2, word: 0.3 } };
const secondsFor = (text: string, level: GameDifficulty) => Math.round(reading[level].decide + reading[level].word * text.trim().split(/\s+/).length);
/** A hand on its way back from the last cut does not cut a card nobody has read yet: up to here, in milliseconds. */
const unread = 600;
/** The tape of a dangerous place. */
const tape = 'absolute inset-x-0 h-2 bg-[repeating-linear-gradient(135deg,var(--color-signal)_0_14px,var(--color-forest-deep)_14px_28px)] opacity-80';

/** "Corta o risco": situations go by, one at a time. The risky ones are cut before they pass; the safe ones are let go. */
export default function RiskCutGame({ module, score, camera, onProgress, onFinish }: BoardProps) {
  const level = levelOf(module);
  const [cards] = useState(() => {
    const all = module.content?.cards ?? [];
    // each card keeps its place in the game: the answers are told by it
    return shuffled(all.length).map(place => ({ ...all[place], place })).filter(({ text }) => text.trim());
  });
  const given = useRef<GameAnswer[]>([]);
  const [index, setIndex] = useState(0);
  const [fate, setFate] = useState<CardFate>({ is: 'waiting' });
  const holder = useRef<HTMLDivElement>(null);
  const timer = useRef<number | undefined>(undefined);
  useEffect(() => () => window.clearTimeout(timer.current), []);
  const shownAt = useRef(0);
  useEffect(() => { shownAt.current = performance.now(); }, [index]);
  const card = cards[index];
  const waiting = fate.is === 'waiting';
  const isLast = index === cards.length - 1;
  const seconds = secondsFor(card.text, level);

  useEffect(() => { onProgress({ done: index + (waiting ? 0 : 1), total: cards.length, label: 'cartas', timed: true }); }, [index, waiting, cards.length, onProgress]);

  function next() {
    if (isLast) { onFinish(resultOf(score, level, { answers: given.current, review: missedCards(module, given.current) })); return; }
    setIndex(index + 1); setFate({ is: 'waiting' });
  }

  /** Cut is said to be risky, and let go is said to be safe. */
  function judge(halves: Halves | null) {
    if (!waiting) return;
    const correct = card.safe === !halves;
    given.current.push({ index: card.place, correct, chosen: halves ? 0 : 1 });
    if (halves) play('swish');
    if (!correct) { score.miss(); setFate({ is: 'missed' }); return; }
    score.hit(100);
    setFate(halves ? { is: 'cut', halves } : { is: 'gone' });
    timer.current = window.setTimeout(next, 950);
  }

  const cutAlong = (from: Point, to: Point) => { if (holder.current) judge(halvesOf(holder.current.getBoundingClientRect(), from, to)); };
  const cutAcross = () => { const { width = 0, height = 0 } = holder.current?.getBoundingClientRect() ?? {}; cutAlong({ x: 0, y: height * 0.7 }, { x: width, y: height * 0.3 }); };
  const blade = useBlade(holder, (from, to) => { if (!camera || performance.now() - shownAt.current > unread) cutAlong(from, to); });
  const clock = useAnswerClock(seconds, index, waiting, () => judge(null));

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (!waiting || event.altKey || event.ctrlKey || event.metaKey || (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight')) return;
      event.preventDefault();
      if (event.key === 'ArrowLeft') cutAcross(); else judge(null);
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  const move = (event: PointerEvent) => { if (event.pointerType === 'touch' || event.buttons === 1) blade.moveTo({ x: event.clientX, y: event.clientY }); };
  const missed = fate.is === 'missed';
  return <div className="flex flex-1 flex-col gap-4 px-4 pb-5 @lg:px-6 @lg:pb-6">
    <div className={cn('relative grid flex-1 touch-none content-center justify-items-center gap-3 overflow-hidden rounded-3xl bg-black/20 py-6 select-none', camera ? 'min-h-[clamp(18rem,calc(100dvh-22rem),26rem)] px-9' : 'min-h-72 px-4')}
      onPointerCancel={blade.lift} onPointerDown={move} onPointerLeave={blade.lift} onPointerMove={move} onPointerUp={blade.lift}>
      {camera && <HandInAir blade={blade} camera={camera} />}
      <span aria-hidden="true" className={cn(tape, 'top-0')} /><span aria-hidden="true" className={cn(tape, 'bottom-0')} />
      <div className={cn('relative w-full max-w-sm', !waiting && 'invisible')}><AnswerClock left={clock} total={seconds} /></div>
      <CutCard fate={fate} key={index} ref={holder} safe={card.safe} text={card.text} />
      <svg aria-hidden="true" className="pointer-events-none absolute inset-0 size-full"><path className="fill-signal" ref={blade.trail} /></svg>
    </div>
    {/* the foot keeps its height, so the card does not move when what is under it changes */}
    <div className="grid min-h-32 content-end gap-3">
      {missed ? <div className="grid gap-3 @lg:flex @lg:items-center @lg:justify-between">
        <div className="min-w-0 @lg:flex-[1_1_16rem]">
          <GameMessage onStage tone="bad">{card.safe ? 'Essa era para deixar passar.' : 'Passou um risco!'}</GameMessage>
          {card.explanation && <p className="m-0 text-base leading-snug text-white/85" data-no-translate>{card.explanation}</p>}
        </div>
        <NextButton by={camera && secondsToRead(card.explanation, false)} className={footButton} onClick={next}>{isLast ? 'Ver resultado' : 'Próxima carta'}</NextButton>
      </div> : <>
        <div className="text-center"><GameMessage onStage tone={waiting ? 'neutral' : 'good'}>{waiting ? 'É arriscado? Corte. É seguro? Deixe passar.' : fate.is === 'cut' ? 'Risco cortado!' : 'Isso mesmo, é seguro.'}</GameMessage></div>
        <div className="mx-auto grid w-full max-w-sm grid-cols-2 gap-3">
          <button className={cn(stageButton.quiet, 'px-3 whitespace-nowrap')} disabled={!waiting} onClick={cutAcross} type="button"><Scissors aria-hidden="true" className="size-5" />Cortar</button>
          <button className={cn(stageButton.quiet, 'px-3 whitespace-nowrap')} disabled={!waiting} onClick={() => judge(null)} type="button"><ArrowUp aria-hidden="true" className="size-5" />Deixar passar</button>
        </div>
      </>}
    </div>
  </div>;
}
