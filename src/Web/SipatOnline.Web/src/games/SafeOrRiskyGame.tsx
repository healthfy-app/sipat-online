import { useEffect, useRef, useState, type ReactNode } from 'react';
import { animate, useMotionValue, useMotionValueEvent, type PanInfo } from 'motion/react';
import { Mirror } from './camera/Mirror';
import { useMissing } from './camera/useCamera';
import { useHeadChoice } from './camera/useHeadChoice';
import { prefersReducedMotion, resultOf, type BoardProps, type GameAnswer } from './gameKit';
import { AnswerClock, hardSeconds, levelOf, useAnswerClock } from './difficulty';
import { missedCards } from './missedCards';
import { NextButton, secondsToRead } from './NextButton';
import { SafeAnswer } from './safe/SafeAnswer';
import { SafeButtons } from './safe/SafeButtons';
import { SafeCard } from './safe/SafeCard';
import { play } from './sound';

const swipeDistance = 110;
const swipeSpeed = 600;
/** How far the head takes the card, which has to go on being read meanwhile. */
const leanDistance = 30;

/**
 * "Seguro ou arriscado?": a deck of situations. The participant throws each card right (safe) or left (risky), with the
 * finger, the buttons, the arrow keys or, in front of the camera, leaning the head to that side; then reads why.
 */
export default function SafeOrRiskyGame({ module, score, camera, onProgress, onFinish }: BoardProps) {
  // each card keeps its place in the game: the answers are told by it
  const cards = (module.content?.cards ?? []).map((item, place) => ({ ...item, place })).filter(item => item.text.trim());
  const given = useRef<GameAnswer[]>([]);
  const [index, setIndex] = useState(0);
  const [answer, setAnswer] = useState<boolean | null>(null);
  const deciding = useRef(false);
  const x = useMotionValue(0);
  const reduced = prefersReducedMotion();
  const card = cards[index];
  const answered = answer !== null;
  const correct = answered && answer === card.safe;
  const isLast = index >= cards.length - 1;

  const level = levelOf(module);
  // the card says which one it is, except over the picture of the camera, where there is no room for it
  useEffect(() => { onProgress({ done: index + (answered ? 1 : 0), total: cards.length, label: 'cartas', counted: !camera, timed: level === 'Hard' }); }, [index, answered, cards.length, camera, level, onProgress]);

  const [timedOut, setTimedOut] = useState(false);
  // the clock waits for who left the picture
  const away = useMissing(camera);
  const clock = useAnswerClock(level === 'Hard' ? hardSeconds.card : null, index, !answered && !away, () => {
    if (answered || deciding.current) return;
    score.miss();
    given.current.push({ index: card.place, correct: false, chosen: null });
    setTimedOut(true); setAnswer(!card.safe);
  });

  async function decide(safe: boolean) {
    if (answered || deciding.current) return;
    deciding.current = true;
    play('flip');
    if (!reduced) await animate(x, safe ? 520 : -520, { duration: 0.28, ease: [0.4, 0, 1, 1] });
    if (safe === card.safe) score.hit(100); else score.miss();
    given.current.push({ index: card.place, correct: safe === card.safe, chosen: safe ? 1 : 0 });
    setAnswer(safe);
    deciding.current = false;
  }

  const head = useHeadChoice(camera, index, side => { void decide(side === 'right'); });
  useMotionValueEvent(head.pull, 'change', pull => {
    if (answered || deciding.current) return;
    if (reduced) x.set(pull * leanDistance); else void animate(x, pull * leanDistance, { type: 'spring', stiffness: 420, damping: 42 });
  });

  function next() {
    if (!isLast) { x.set(0); setAnswer(null); setTimedOut(false); setIndex(index + 1); return; }
    onFinish(resultOf(score, level, { answers: given.current, review: missedCards(module, given.current) }));
  }

  function release(info: PanInfo) {
    if (Math.abs(info.offset.x) > swipeDistance || Math.abs(info.velocity.x) > swipeSpeed) void decide(info.offset.x > 0);
    else if (reduced) x.set(0);
    else void animate(x, 0, { type: 'spring', stiffness: 500, damping: 32 });
  }

  useEffect(() => {
    function onKey(event: KeyboardEvent) {
      if (event.altKey || event.ctrlKey || event.metaKey) return;
      if (event.target instanceof HTMLInputElement || event.target instanceof HTMLTextAreaElement) return;
      if (!answered && event.key === 'ArrowRight') { event.preventDefault(); void decide(true); }
      if (!answered && event.key === 'ArrowLeft') { event.preventDefault(); void decide(false); }
      // Enter or Space moves on even when focus is not on the button (e.g. after a mouse swipe)
      if (answered && (event.key === 'Enter' || event.key === ' ') && !(event.target instanceof HTMLButtonElement)) { event.preventDefault(); next(); }
    }
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  const controls = answered
    ? <div className="mx-auto w-full max-w-sm"><NextButton away={away} by={camera && secondsToRead(card.explanation, correct)} className="w-full" onClick={next}>{isLast ? 'Ver resultado' : 'Próxima carta'}</NextButton></div>
    : <SafeButtons held={head.held} onDecide={safe => void decide(safe)} />;
  const timer: ReactNode = clock !== null && <div className="mx-auto w-full max-w-sm"><AnswerClock left={clock} total={hardSeconds.card} /></div>;

  if (camera) return <div className="my-auto grid gap-3 px-3 pb-3 @lg:px-5">
    {timer}
    <div className="relative flex h-[clamp(20rem,calc(100dvh-15.5rem),27rem)] flex-col justify-between gap-4 overflow-hidden rounded-3xl px-3 pt-5 pb-3 @lg:px-6 @lg:pb-5">
      <Mirror camera={camera} notice="middle" shade="bg-linear-to-t from-forest-deep/60 to-transparent to-35%" />
      {answered ? <SafeAnswer card={card} className="relative mx-auto w-full max-w-sm gap-2 p-4" compact correct={correct} timedOut={timedOut} />
        : <div className="relative mx-auto min-h-28 w-full max-w-sm"><SafeCard key={index} small text={card.text} travel={leanDistance} x={x} /></div>}
      <div className="relative">{controls}</div>
    </div>
  </div>;

  return <div className="flex flex-1 flex-col gap-4 overflow-hidden p-4 @lg:p-6">
    {timer}
    {/* the card is as tall as the phone lets it be: there is more to read on its other side */}
    <div className="relative mx-auto my-auto grid max-h-96 min-h-72 w-full max-w-sm flex-1 @lg:max-h-[26rem] @lg:min-h-80">
      {/* the next cards peek from behind, so the deck reads as a stack */}
      {[2, 1].map(depth => index + depth < cards.length && <div aria-hidden="true"
        className="absolute inset-0 rounded-3xl border border-border bg-card shadow-card"
        key={`behind-${depth}`} style={{ transform: `translateY(${depth * 10}px) scale(${1 - depth * 0.04})`, opacity: 1 - depth * 0.25 }} />)}
      {answered ? <SafeAnswer card={card} className="absolute inset-0" correct={correct} timedOut={timedOut} />
        : <SafeCard key={index} onRelease={release} text={card.text} travel={swipeDistance} x={x}>
          <p className="m-0 text-sm font-semibold tracking-[0.06em] text-muted-foreground uppercase">Carta {index + 1} de {cards.length}</p>
        </SafeCard>}
    </div>
    {controls}
  </div>;
}
