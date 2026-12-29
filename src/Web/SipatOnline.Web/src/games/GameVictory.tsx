import { useEffect, useId, useState } from 'react';
import { motion } from 'motion/react';
import { RotateCcw, Star, ThumbsDown, ThumbsUp, Trophy } from 'lucide-react';
import { CountUp } from '@/components/ui/count-up';
import { Sparkle } from '@/components/ui/sparkle';
import { cn } from '@/lib/utils';
import { GameConfetti } from './GameConfetti';
import { formatSeconds, prefersReducedMotion, type GameResult } from './gameKit';
import { GameReviewList } from './GameReviewList';
import { play } from './sound';
import { pop, rise, stageButton } from './stageLooks';

const verdicts = { 3: 'Perfeito!', 2: 'Mandou bem!', 1: 'Concluído!' } as const;
/** Under the verdict, what the stars mean and what there is still to win. */
const nextTo = { 3: 'Você ganhou as três estrelas.', 2: 'Faltou pouco para as três estrelas.', 1: 'Jogue de novo para ganhar mais estrelas.' } as const;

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
  // each star sounds as it lands
  useEffect(() => {
    const timers = Array.from({ length: result.stars }, (_, place) => window.setTimeout(() => play('star', place * 2), reduced ? 0 : 330 + place * 180));
    if (result.stars >= 2) timers.push(window.setTimeout(() => play('win'), reduced ? 0 : 950));
    return () => timers.forEach(timer => window.clearTimeout(timer));
  }, [result.stars, reduced]);
  const [liked, setLiked] = useState<boolean | null>(null);
  const likeId = useId();
  const react = (answer: boolean) => {
    // the same button again takes the answer back
    const next = liked === answer ? null : answer;
    setLiked(next);
    onReact?.(next);
  };
  return <motion.div animate="shown" className="relative my-auto grid justify-items-center gap-5 overflow-hidden px-5 pt-2 pb-7 text-center @lg:px-10"
    initial={reduced ? false : 'hidden'} role="status" transition={{ delayChildren: 0.75, staggerChildren: 0.09 }}>
    {celebrate && <GameConfetti />}
    <div aria-label={`${result.stars} de 3 estrelas`} className="flex items-end gap-2.5" role="img">
      {[1, 2, 3].map(position => {
        const lit = position <= result.stars;
        return <motion.span animate={{ scale: 1, rotate: 0, opacity: 1 }} className={cn('relative grid place-items-center', position === 2 && '-translate-y-2')}
          initial={reduced ? false : { scale: 0.4, rotate: -40, opacity: 0 }} key={position}
          transition={{ delay: 0.15 + position * 0.18, type: 'spring', stiffness: 380, damping: 16 }}>
          <Star aria-hidden="true" className={cn(position === 2 ? 'size-[4.5rem]' : 'size-14', lit ? 'text-gold-139 drop-shadow-[0_8px_18px_--alpha(var(--color-gold-139)/55%)]' : 'text-white/20')}
            fill={lit ? 'currentColor' : 'none'} strokeWidth={1.5} />
          {lit && starSparkles.map(place => <Sparkle className={cn(place, 'text-white opacity-0 motion-safe:animate-twinkle')} key={place} />)}
        </motion.span>;
      })}
    </div>
    <motion.div className="grid gap-1" variants={rise}>
      <p className="m-0 font-display text-4xl leading-tight font-bold tracking-tight text-white">{verdicts[result.stars]}</p>
      <p className="m-0 text-base text-white/75">{nextTo[result.stars]}</p>
    </motion.div>
    {ranking && <motion.p className="relative m-0 inline-flex items-center gap-2 overflow-hidden rounded-full bg-signal px-4 py-2 font-display text-[0.9375rem] font-bold text-forest-deep shadow-[0_14px_30px_-14px_--alpha(var(--color-signal)/70%)]" variants={pop}>
      <Trophy aria-hidden="true" className="size-4 shrink-0" />
      <span>{ranking.improved
        ? <><span className="tabular-nums">{ranking.points.toLocaleString('pt-BR')}</span> pontos no ranking dos jogos</>
        : <>O ranking guarda seu melhor resultado: <span className="tabular-nums">{ranking.points.toLocaleString('pt-BR')}</span> pontos</>}</span>
      <span aria-hidden="true" className="pointer-events-none absolute inset-y-0 left-0 hidden w-1/4 bg-linear-to-r from-transparent via-white/55 to-transparent motion-safe:block motion-safe:animate-shine" />
    </motion.p>}
    <motion.dl className="m-0 grid w-full max-w-md grid-cols-3 gap-2" variants={rise}>
      {([['Pontos', <CountUp delay={0.9} key="points" value={result.score} />], ['Acertos', `${accuracy}%`], ['Tempo', formatSeconds(result.seconds)]] as const).map(([label, value]) =>
        <div className="rounded-2xl bg-white/8 px-2 py-3 ring-1 ring-white/10 ring-inset" key={label}>
          <dt className="text-sm text-white/70">{label}</dt>
          <dd className="m-0 font-display text-2xl leading-tight font-bold tabular-nums text-white">{value}</dd>
        </div>)}
    </motion.dl>
    <motion.div className="flex flex-wrap justify-center gap-2.5" variants={rise}>
      <button autoFocus className={cn(stageButton.gold, 'min-w-44')} onClick={onContinue} type="button">Continuar</button>
      <button className={stageButton.quiet} onClick={onReplay} type="button"><RotateCcw aria-hidden="true" className="size-4" />Jogar de novo</button>
    </motion.div>
    {!!result.review?.length && <motion.div className="grid w-full justify-items-center" variants={rise}><GameReviewList review={result.review} /></motion.div>}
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
