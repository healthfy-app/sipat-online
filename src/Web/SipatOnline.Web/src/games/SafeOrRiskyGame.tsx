import { useEffect, useRef, useState } from 'react';
import { animate, motion, useMotionValue, useTransform, type PanInfo } from 'motion/react';
import { ArrowRight, Check, ThumbsDown, ThumbsUp, X } from 'lucide-react';
import type { GameModule } from '@/api';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { prefersReducedMotion, starsFor, type FinishGame, type GameAnswer, type useGameScore, type HudProgress } from './gameKit';
import { stageButton } from './stageLooks';
import { AnswerClock, hardSeconds, levelOf, useAnswerClock } from './difficulty';

const swipeDistance = 110;
const swipeSpeed = 600;
/** The stamps that show up as the card is dragged to a side. */
const stamp = 'absolute top-5 rounded-[.5rem] border-3 border-current px-[.6rem] py-1 text-[1.05rem] font-extrabold tracking-[.06em] uppercase';

/**
 * "Seguro ou arriscado?": a deck of situations. The participant throws each card right (safe)
 * or left (risky), or uses the buttons and arrow keys, then reads why.
 */
export default function SafeOrRiskyGame({ module, score, onProgress, onFinish }: {
  module: GameModule; score: ReturnType<typeof useGameScore>;
  onProgress: (progress: HudProgress) => void; onFinish: FinishGame;
}) {
  // each card keeps its place in the game: the answers are told by it
  const cards = (module.content?.cards ?? []).map((item, place) => ({ ...item, place })).filter(item => item.text.trim());
  const given = useRef<GameAnswer[]>([]);
  const [index, setIndex] = useState(0);
  const [answer, setAnswer] = useState<boolean | null>(null);
  const deciding = useRef(false);
  const x = useMotionValue(0);
  const rotate = useTransform(x, [-240, 240], [-14, 14]);
  const safeStamp = useTransform(x, [20, swipeDistance], [0, 1]);
  const riskyStamp = useTransform(x, [-swipeDistance, -20], [1, 0]);
  const reduced = prefersReducedMotion();
  const card = cards[index];
  const answered = answer !== null;
  const correct = answered && answer === card.safe;
  const isLast = index >= cards.length - 1;

  useEffect(() => { onProgress({ done: index + (answered ? 1 : 0), total: cards.length, label: 'cartas' }); }, [index, answered, cards.length, onProgress]);

  const level = levelOf(module);
  const [timedOut, setTimedOut] = useState(false);
  const clock = useAnswerClock(level === 'Hard' ? hardSeconds.card : null, index, !answered, () => {
    if (answered || deciding.current) return;
    score.miss();
    given.current.push({ index: card.place, correct: false, chosen: null });
    setTimedOut(true); setAnswer(!card.safe);
  });

  async function decide(safe: boolean) {
    if (answered || deciding.current) return;
    deciding.current = true;
    if (!reduced) await animate(x, safe ? 520 : -520, { duration: 0.28, ease: [0.4, 0, 1, 1] });
    if (safe === card.safe) score.hit(100); else score.miss();
    given.current.push({ index: card.place, correct: safe === card.safe, chosen: safe ? 1 : 0 });
    setAnswer(safe);
    deciding.current = false;
  }

  function next() {
    if (!isLast) { x.set(0); setAnswer(null); setTimedOut(false); setIndex(index + 1); return; }
    const { score: points, hits, misses } = score.current();
    onFinish({ score: points, hits, misses, stars: starsFor(hits, misses, level), answers: given.current });
  }

  function release(_: unknown, info: PanInfo) {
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

  return <div className="grid gap-4 overflow-hidden p-4 @lg:p-6">
    {clock !== null && <div className="mx-auto w-full max-w-sm"><AnswerClock left={clock} total={hardSeconds.card} /></div>}
    <div className="relative mx-auto grid h-72 w-full max-w-sm @lg:h-80">
      {/* the next cards peek from behind, so the deck reads as a stack */}
      {[2, 1].map(depth => index + depth < cards.length && <div aria-hidden="true"
        className="absolute inset-0 rounded-3xl border border-border bg-card shadow-card"
        key={`behind-${depth}`} style={{ transform: `translateY(${depth * 10}px) scale(${1 - depth * 0.04})`, opacity: 1 - depth * 0.25 }} />)}

      {!answered ? <motion.div
        className="absolute inset-0 grid cursor-grab touch-none content-center justify-items-center gap-4 rounded-3xl border border-border bg-card p-6 text-center text-foreground shadow-overlay select-none active:cursor-grabbing"
        // dragging follows the hand, so it stays on with reduced motion; only the fly-away is skipped
        drag="x" dragElastic={0.9} dragMomentum={false} key={index} onDragEnd={release}
        style={{ x, rotate }}>
        <motion.span aria-hidden="true" className={cn(stamp, '-rotate-10 text-destructive left-5')} style={{ opacity: riskyStamp }}>Arriscado</motion.span>
        <motion.span aria-hidden="true" className={cn(stamp, 'rotate-10 text-success right-5')} style={{ opacity: safeStamp }}>Seguro</motion.span>
        <p className="m-0 text-xs font-semibold tracking-[0.08em] text-muted-foreground uppercase">Carta {index + 1} de {cards.length}</p>
        <h4 className="m-0 font-display text-xl leading-snug font-bold [text-wrap:balance] @lg:text-2xl" data-no-translate>{card.text}</h4>
        <p className="m-0 text-sm text-muted-foreground">É seguro ou arriscado?</p>
      </motion.div> : <motion.div
        animate={{ opacity: 1, scale: 1, rotateY: 0 }}
        className={cn('absolute inset-0 grid content-center justify-items-center gap-3 rounded-3xl border-2 p-6 text-center text-foreground shadow-overlay select-none',
          correct ? 'border-success bg-success-soft' : 'border-destructive bg-destructive-soft')}
        initial={reduced ? false : { opacity: 0, scale: 0.92, rotateY: -25 }} key={`answer-${index}`} role="status"
        transition={{ type: 'spring', stiffness: 320, damping: 24 }}>
        <span aria-hidden="true" className={cn('grid size-12 place-items-center rounded-full text-white', correct ? 'bg-success' : 'bg-destructive')}>
          {correct ? <Check className="size-6" /> : <X className="size-6" />}
        </span>
        <p className={cn('m-0 text-lg font-bold', correct ? 'text-success' : 'text-destructive')}>
          {correct ? 'Acertou!' : timedOut ? 'O tempo acabou.' : 'Não foi dessa vez.'} {card.safe ? 'É seguro.' : 'É arriscado.'}
        </p>
        <p className="m-0 text-sm font-medium [text-wrap:balance]" data-no-translate>{card.text}</p>
        {card.explanation && <p className="m-0 text-sm text-muted-foreground [text-wrap:balance]" data-no-translate>{card.explanation}</p>}
      </motion.div>}
    </div>

    {!answered ? <div className="mx-auto grid w-full max-w-sm grid-cols-2 gap-3">
      <Button className="h-14 rounded-2xl border-transparent font-display text-base font-bold text-destructive shadow-[0_16px_30px_-18px_rgb(0_0_0/80%)] hover:border-destructive hover:bg-destructive-soft hover:text-destructive"
        onClick={() => void decide(false)} variant="outline"><ThumbsDown className="size-5" />Arriscado</Button>
      <Button className="h-14 rounded-2xl border-transparent font-display text-base font-bold text-success shadow-[0_16px_30px_-18px_rgb(0_0_0/80%)] hover:border-success hover:bg-success-soft hover:text-success"
        onClick={() => void decide(true)} variant="outline">Seguro<ThumbsUp className="size-5" /></Button>
    </div> : <div className="mx-auto w-full max-w-sm">
      <button autoFocus className={cn(stageButton.gold, 'w-full')} onClick={next} type="button">{isLast ? 'Ver resultado' : 'Próxima carta'}<ArrowRight aria-hidden="true" className="size-4" /></button>
    </div>}
  </div>;
}
