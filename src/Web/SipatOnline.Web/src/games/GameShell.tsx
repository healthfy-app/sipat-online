import { useEffect, useId, useState, type ReactNode } from 'react';
import { AnimatePresence, motion, type Variants } from 'motion/react';
import { Flame, Play, RotateCcw, Star, ThumbsDown, ThumbsUp, Timer, Trophy } from 'lucide-react';
import type { GameModule } from '@/api';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { easeOut } from '@/ui/motion';
import { formatSeconds, prefersReducedMotion, type GameResult } from './gameKit';
import { LevelBadge, levelOf, levelRule } from './difficulty';
import { gameLooks } from './gameTypes';

export interface HudProgress { done: number; total: number; label: string }

const singular: Record<string, string> = { perguntas: 'pergunta', 'situações': 'situação', riscos: 'risco', pares: 'par' };

/**
 * The games have one look, the forest green and gold of the ranking, whatever the company's colour: the boards drawn
 * with the design system's tokens (primary, accent, muted...) read these values inside the stage.
 */
const stageTokens = '[--brand-primary:var(--color-action)] [--brand-soft:var(--color-moss-48)] [--ink:var(--color-forest)] [--muted:var(--color-ink-quiet)] [--surface:var(--color-white)] [--surface-soft:var(--color-mist-33)] [--line:var(--color-moss-91)] [--line-strong:var(--color-moss-188)]';

/** The buttons of the stage: the golden one is the way forward, the quiet one is everything else. */
export const stageButton = {
  gold: cn('m-0 inline-flex min-h-12 cursor-pointer items-center justify-center gap-2 rounded-full border-0 bg-signal px-6 font-display text-base font-bold text-forest-deep',
    'shadow-[0_14px_30px_-14px_--alpha(var(--color-signal)/70%)] transition-[translate,scale,filter] duration-150 ease-out hover:-translate-y-0.5 hover:brightness-105',
    'active:translate-y-0 active:scale-[0.97] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white'),
  quiet: cn('m-0 inline-flex min-h-12 cursor-pointer items-center justify-center gap-2 rounded-full border border-solid border-white/25 bg-transparent px-5 font-display text-base font-semibold text-white',
    'transition-colors duration-150 hover:bg-white/10 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal'),
};

const rise: Variants = {
  hidden: { opacity: 0, y: 14 },
  shown: { opacity: 1, y: 0, transition: { duration: 0.45, ease: easeOut } },
};
const pop: Variants = {
  hidden: { opacity: 0, scale: 0.6 },
  shown: { opacity: 1, scale: 1, transition: { type: 'spring', stiffness: 360, damping: 18 } },
};

/**
 * Text and buttons take the stage's type unless a class says otherwise, and browsers must not gray out disabled buttons
 * (answered options and turned cards stay readable). Zero weight, so the other classes win.
 * --game-deep is the dark end of the back of a card.
 */
const frameType = '[--game-deep:color-mix(in_srgb,var(--brand-primary,var(--color-sipat))_55%,var(--color-moss-815))] [:where(&)_:where(h3,h4,p,ol,ul,dl,dd,button)]:[font-family:inherit] [:where(&_button)]:text-inherit';

/** Stage shared by every game: the green ground with its light and stars, the game's name, and the way out. */
export function GameFrame({ module, titleId, onSkip, showSkip, children }: {
  module: GameModule; titleId: string; onSkip: () => void; showSkip: boolean; children: ReactNode;
}) {
  const look = gameLooks[module.gameType];
  const Icon = look.icon;
  return <section aria-labelledby={titleId}
    className={cn(frameType, '@container relative isolate flex min-w-0 flex-col overflow-hidden rounded-3xl bg-forest-deep font-rank text-base leading-normal text-white shadow-overlay', stageTokens)}>
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 bg-[radial-gradient(120%_85%_at_50%_0%,var(--color-fern-594)_0%,var(--color-forest)_52%,var(--color-forest-deep)_100%)]" />
    <Sparkle className="absolute top-5 right-[24%] -z-10 size-2.5 text-signal/60 motion-safe:animate-twinkle" />
    <Sparkle className="absolute top-[44%] left-2.5 -z-10 size-2 text-mint/50 motion-safe:animate-twinkle [animation-delay:900ms]" />
    <Sparkle className="absolute right-3 bottom-[16%] -z-10 size-3 text-white/35 motion-safe:animate-twinkle [animation-delay:1600ms]" />
    <header className="flex items-center gap-3 px-4 pt-4 pb-3 @lg:px-6 @lg:pt-5 @lg:pb-4">
      <span aria-hidden="true" className="grid size-11 shrink-0 place-items-center rounded-2xl bg-white/10 text-mint ring-1 ring-white/15 ring-inset">
        <Icon className="size-5" />
      </span>
      <div className="min-w-0 flex-1">
        <p className="m-0 text-[0.6875rem] leading-tight font-bold tracking-[0.08em] text-mint uppercase">{look.label}</p>
        <h3 className="m-0 truncate font-display text-lg leading-tight font-bold text-white @lg:text-xl" data-no-translate id={titleId}>{module.title}</h3>
      </div>
      {showSkip && <button className="m-0 inline-flex min-h-10 shrink-0 cursor-pointer items-center rounded-full border-0 bg-transparent px-3.5 font-display text-[0.9375rem] font-medium text-white/75 transition-colors hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal"
        onClick={onSkip} type="button">Pular</button>}
    </header>
    {children}
  </section>;
}

/** The white card a board plays on, over the green stage: the boards drawn for a light ground sit here. */
export function GameSurface({ children }: { children: ReactNode }) {
  return <div className="mx-3 mb-3 overflow-hidden rounded-2xl bg-white text-foreground shadow-[0_24px_48px_-28px_rgb(0_0_0/85%)] @lg:mx-5 @lg:mb-5">{children}</div>;
}

export function GameIntro({ module, onStart, ranked = false }: {
  module: GameModule; onStart: () => void;
  /** The points of this game go to the company's ranking. */
  ranked?: boolean;
}) {
  const look = gameLooks[module.gameType];
  const Icon = look.icon;
  return <motion.div animate="shown" className="grid justify-items-center gap-5 px-5 pt-2 pb-8 text-center @lg:px-10"
    initial={prefersReducedMotion() ? false : 'hidden'} transition={{ staggerChildren: 0.08 }}>
    <motion.span aria-hidden="true" className="relative grid size-20 place-items-center rounded-full bg-signal text-forest-deep shadow-[0_18px_40px_-14px_--alpha(var(--color-signal)/65%)]" variants={pop}>
      <Icon className="size-9" strokeWidth={1.75} />
      <Sparkle className="absolute -top-1.5 -right-2.5 size-3.5 text-signal opacity-0 motion-safe:animate-twinkle" />
      <Sparkle className="absolute bottom-1 -left-4 size-2.5 text-white opacity-0 motion-safe:animate-twinkle [animation-delay:1100ms]" />
    </motion.span>
    <motion.div className="grid justify-items-center gap-1.5" variants={rise}>
      <p className="m-0 text-sm text-white/65">Atividade opcional · não bloqueia seu progresso</p>
      <p className="m-0 font-display text-3xl leading-tight font-bold tracking-tight text-white">{look.label}</p>
      <div className="mt-1 flex flex-wrap justify-center gap-1.5">
        <LevelBadge level={levelOf(module)} />
        {ranked && <p className="m-0 inline-flex items-center gap-1.5 rounded-full bg-signal/15 px-3 py-1 text-xs font-bold text-signal ring-1 ring-signal/40 ring-inset">
          <Trophy aria-hidden="true" className="size-3.5" />Vale pontos no ranking
        </p>}
      </div>
    </motion.div>
    <motion.ol className="m-0 grid w-full max-w-md list-none gap-2 p-0 text-left" variants={rise}>
      {[...look.howTo, ...(levelRule(module.gameType, levelOf(module)) ? [levelRule(module.gameType, levelOf(module))!] : [])].map((step, index) => <li className="flex items-start gap-3 rounded-2xl bg-white/8 px-3.5 py-3 text-[0.9375rem] leading-snug text-white/90 ring-1 ring-white/10 ring-inset" key={step}>
        <span aria-hidden="true" className="grid size-6 shrink-0 place-items-center rounded-full bg-mint font-display text-xs font-bold text-forest-deep">{index + 1}</span>
        <span className="pt-px">{step}</span>
      </li>)}
    </motion.ol>
    <motion.div variants={rise}>
      <button autoFocus className={cn(stageButton.gold, 'min-w-48')} onClick={onStart} type="button"><Play aria-hidden="true" className="size-4" fill="currentColor" />Começar</button>
    </motion.div>
  </motion.div>;
}

/** 3, 2, 1, Vai! — skipped entirely when the user prefers less motion. */
export function GameCountdown({ onDone }: { onDone: () => void }) {
  const [step, setStep] = useState(3);
  useEffect(() => {
    if (step < 0) { onDone(); return; }
    const timer = window.setTimeout(() => setStep(step - 1), step === 0 ? 450 : 620);
    return () => window.clearTimeout(timer);
  }, [step, onDone]);
  return <div aria-live="assertive" className="grid min-h-72 place-items-center" role="status">
    <AnimatePresence mode="popLayout">
      {step >= 0 && <motion.span animate={{ opacity: 1, scale: 1 }}
        className="font-display text-8xl leading-none font-bold tracking-tight text-signal drop-shadow-[0_12px_32px_--alpha(var(--color-signal)/45%)]"
        exit={{ opacity: 0, scale: 1.6 }} initial={{ opacity: 0, scale: 0.4 }} key={step} transition={{ type: 'spring', stiffness: 420, damping: 22 }}>
        {step === 0 ? 'Vai!' : step}
      </motion.span>}
    </AnimatePresence>
  </div>;
}

export function GameHud({ score, streak, lastGain, gainId, seconds, progress }: {
  score: number; streak: number; lastGain: number; gainId: number; seconds: number; progress: HudProgress | null;
}) {
  const percent = progress && progress.total ? Math.round(progress.done / progress.total * 100) : 0;
  return <div className="mx-3 mb-3 overflow-hidden rounded-2xl bg-white/8 ring-1 ring-white/10 ring-inset @lg:mx-5 @lg:mb-4">
    <div className="flex flex-wrap items-center gap-2 px-3.5 py-2.5">
      <span className="relative inline-flex items-center gap-1.5 rounded-full bg-signal px-3 py-1 font-display text-sm font-bold text-forest-deep tabular-nums">
        <Trophy aria-hidden="true" className="size-4" />
        <span aria-label={`${score} pontos`}>{score}</span>
        <AnimatePresence>
          {lastGain > 0 && <motion.span animate={{ opacity: 0, y: -34 }} aria-hidden="true"
            className="pointer-events-none absolute -top-3 right-0 font-display text-sm font-bold text-white" initial={{ opacity: 1, y: -6 }}
            key={gainId} transition={{ duration: 0.9, ease: 'easeOut' }}>+{lastGain}</motion.span>}
        </AnimatePresence>
      </span>
      <AnimatePresence>
        {streak >= 2 && <motion.span animate={{ opacity: 1, scale: 1 }}
          className="inline-flex items-center gap-1 rounded-full bg-linear-to-r from-copper-215 to-signal px-2.5 py-1 font-display text-sm font-bold text-forest-deep"
          exit={{ opacity: 0, scale: 0.6 }} initial={{ opacity: 0, scale: 0.6 }} key={Math.min(streak, 3)} transition={{ type: 'spring', stiffness: 420, damping: 18 }}>
          <Flame aria-hidden="true" className="size-4" />Combo x{Math.min(streak, 3)}
        </motion.span>}
      </AnimatePresence>
      <span className="ml-auto inline-flex items-center gap-1.5 text-sm text-white/70 tabular-nums">
        <Timer aria-hidden="true" className="size-4" /><span aria-label={`Tempo ${formatSeconds(seconds)}`}>{formatSeconds(seconds)}</span>
      </span>
      {progress && <span className="text-sm font-semibold text-white tabular-nums">{progress.done} de {progress.total} {progress.total === 1 ? singular[progress.label] ?? progress.label : progress.label}</span>}
    </div>
    {progress && <div aria-hidden="true" className="h-1.5 bg-white/12">
      <div className="h-full rounded-r-full bg-signal transition-[width] duration-500 ease-out" style={{ width: `${percent}%` }} />
    </div>}
  </div>;
}

const verdicts = { 3: 'Perfeito!', 2: 'Mandou bem!', 1: 'Concluído!' } as const;

/** Where the lit stars twinkle: around each one, never over it. */
const starSparkles = [
  'absolute -top-1.5 -right-1.5 size-3',
  'absolute -bottom-0.5 -left-2 size-2 [animation-delay:800ms]',
];

export function GameVictory({ result, onContinue, onReplay, ranking, onReact }: {
  result: GameResult; onContinue: () => void; onReplay: () => void;
  /** The game counts for the ranking: the points that stay there (the best try so far) and whether this try raised them. */
  ranking?: { points: number; improved: boolean };
  /** Asks whether the participant liked the game and tells the answer; absent where a game is only being tried out. */
  onReact?: (liked: boolean | null) => void;
}) {
  const total = result.hits + result.misses;
  const accuracy = total ? Math.round(result.hits / total * 100) : 100;
  const reduced = prefersReducedMotion();
  const celebrate = result.stars >= 2 && !reduced;
  const [liked, setLiked] = useState<boolean | null>(null);
  const likeId = useId();
  const react = (answer: boolean) => {
    // the same button again takes the answer back
    const next = liked === answer ? null : answer;
    setLiked(next);
    onReact?.(next);
  };
  return <motion.div animate="shown" className="relative grid justify-items-center gap-5 overflow-hidden px-5 pt-2 pb-7 text-center @lg:px-10"
    initial={reduced ? false : 'hidden'} role="status" transition={{ delayChildren: 0.75, staggerChildren: 0.09 }}>
    {celebrate && <Confetti />}
    <div aria-label={`${result.stars} de 3 estrelas`} className="flex items-end gap-2.5" role="img">
      {[1, 2, 3].map(position => {
        const lit = position <= result.stars;
        return <motion.span animate={{ scale: 1, rotate: 0, opacity: 1 }} className={cn('relative grid place-items-center', position === 2 && '-translate-y-2')}
          initial={reduced ? false : { scale: 0, rotate: -40, opacity: 0 }} key={position}
          transition={{ delay: 0.15 + position * 0.18, type: 'spring', stiffness: 380, damping: 16 }}>
          <Star aria-hidden="true" className={cn(position === 2 ? 'size-[4.5rem]' : 'size-14', lit ? 'text-gold-139 drop-shadow-[0_8px_18px_--alpha(var(--color-gold-139)/55%)]' : 'text-white/20')}
            fill={lit ? 'currentColor' : 'none'} strokeWidth={1.5} />
          {lit && starSparkles.map(place => <Sparkle className={cn(place, 'text-white opacity-0 motion-safe:animate-twinkle')} key={place} />)}
        </motion.span>;
      })}
    </div>
    <motion.div className="grid gap-1" variants={rise}>
      <p className="m-0 font-display text-4xl leading-tight font-bold tracking-tight text-white">{verdicts[result.stars]}</p>
      <p className="m-0 text-[0.9375rem] text-white/65">Atividade concluída.</p>
    </motion.div>
    {ranking && <motion.p className="relative m-0 inline-flex items-center gap-2 overflow-hidden rounded-full bg-signal px-4 py-2 font-display text-[0.9375rem] font-bold text-forest-deep shadow-[0_14px_30px_-14px_--alpha(var(--color-signal)/70%)]" variants={pop}>
      <Trophy aria-hidden="true" className="size-4 shrink-0" />
      <span>{ranking.improved
        ? <><span className="tabular-nums">{ranking.points.toLocaleString('pt-BR')}</span> pontos no ranking dos jogos</>
        : <>O ranking guarda seu melhor resultado: <span className="tabular-nums">{ranking.points.toLocaleString('pt-BR')}</span> pontos</>}</span>
      <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />
    </motion.p>}
    <motion.dl className="m-0 grid w-full max-w-md grid-cols-3 gap-2" variants={rise}>
      {([['Pontos', <CountUp delay={0.9} key="points" value={result.score} />], ['Precisão', `${accuracy}%`], ['Tempo', formatSeconds(result.seconds)]] as const).map(([label, value]) =>
        <div className="rounded-2xl bg-white/8 px-2 py-3 ring-1 ring-white/10 ring-inset" key={label}>
          <dt className="text-xs text-white/60">{label}</dt>
          <dd className="m-0 font-display text-2xl leading-tight font-bold tabular-nums text-white">{value}</dd>
        </div>)}
    </motion.dl>
    <motion.div className="flex flex-wrap justify-center gap-2.5" variants={rise}>
      <button autoFocus className={cn(stageButton.gold, 'min-w-44')} onClick={onContinue} type="button">Continuar</button>
      <button className={stageButton.quiet} onClick={onReplay} type="button"><RotateCcw aria-hidden="true" className="size-4" />Jogar de novo</button>
    </motion.div>
    {onReact && <motion.div className="grid w-full max-w-md justify-items-center gap-2.5 border-0 border-t border-solid border-white/12 pt-4" variants={rise}>
      <p className="m-0 text-sm font-semibold text-white/75" id={likeId}>
        {liked === null ? 'Gostou deste jogo?' : liked ? 'Que bom! Obrigado por contar.' : 'Obrigado por contar. Vamos melhorar.'}
      </p>
      <div aria-labelledby={likeId} className="flex gap-2.5" role="group">
        {([[true, 'Gostei', ThumbsUp], [false, 'Não gostei', ThumbsDown]] as const).map(([answer, label, Icon]) => {
          const chosen = liked === answer;
          return <motion.button animate={chosen && !reduced ? { scale: [1, 1.22, 1], rotate: answer ? [0, -12, 0] : [0, 12, 0] } : { scale: 1, rotate: 0 }}
            aria-label={label} aria-pressed={chosen} key={label} onClick={() => react(answer)} transition={{ duration: 0.4 }} type="button" whileTap={{ scale: 0.9 }}
            className={cn('m-0 grid size-12 cursor-pointer place-items-center rounded-full border border-solid p-0 transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-signal',
              chosen ? (answer ? 'border-mint bg-mint text-forest-deep' : 'border-white bg-white text-forest-deep')
                : 'border-white/25 bg-white/8 text-white/80 hover:bg-white/14 hover:text-white')}>
            <Icon aria-hidden="true" className="size-5" fill={chosen ? 'currentColor' : 'none'} />
          </motion.button>;
        })}
      </div>
    </motion.div>}
  </motion.div>;
}

const confettiColors = ['bg-signal', 'bg-mint', 'bg-fern-270', 'bg-white', 'bg-coral-270'];

function Confetti() {
  const [pieces] = useState(() => Array.from({ length: 42 }, (_, index) => ({
    id: index,
    x: (Math.random() - 0.5) * 640,
    y: 260 + Math.random() * 220,
    rotate: (Math.random() - 0.5) * 720,
    delay: Math.random() * 0.25,
    color: confettiColors[index % confettiColors.length],
    wide: index % 3 === 0,
  })));
  return <div aria-hidden="true" className="pointer-events-none absolute inset-x-0 top-6 flex justify-center">
    {pieces.map(piece => <motion.span animate={{ x: piece.x, y: piece.y, rotate: piece.rotate, opacity: [1, 1, 0] }}
      className={cn('absolute rounded-[2px]', piece.wide ? 'h-2 w-3' : 'h-3 w-1.5', piece.color)} initial={{ x: 0, y: 0, opacity: 1 }} key={piece.id}
      transition={{ duration: 1.6, delay: piece.delay, ease: [0.2, 0.7, 0.4, 1] }} />)}
  </div>;
}

/** What a board says about the last move, on its white card. */
export function GameMessage({ tone = 'neutral', children }: { tone?: 'neutral' | 'good' | 'bad'; children: ReactNode }) {
  return <p aria-live="polite" className={cn('m-0 min-h-6 text-sm font-semibold',
    tone === 'good' && 'text-success', tone === 'bad' && 'text-destructive', tone === 'neutral' && 'text-muted-foreground')} role="status">{children}</p>;
}

export function useTitleId() { return useId(); }
