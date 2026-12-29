import { AnimatePresence, motion } from 'motion/react';
import { Flame, Timer, Trophy } from 'lucide-react';
import { cn } from '@/lib/utils';
import { formatSeconds, type HudProgress } from './gameKit';

const singular: Record<string, string> = { perguntas: 'pergunta', 'situações': 'situação', riscos: 'risco', pares: 'par', cartas: 'carta', palavras: 'palavra', frases: 'frase', 'peças': 'peça', etapas: 'etapa' };

/**
 * The scoreboard over a board: the points, the combo, the time and how far the game is. One of each on the screen: where
 * the board counts its own cards or has a clock of its own, this one keeps quiet; and on a phone, where both do not
 * fit beside the points, the count is what stays, with its name.
 */
export function GameHud({ score, streak, lastGain, gainId, seconds, progress }: {
  score: number; streak: number; lastGain: number; gainId: number; seconds: number; progress: HudProgress | null;
}) {
  const percent = progress && progress.total ? Math.round(progress.done / progress.total * 100) : 0;
  const counts = !!progress && !progress.counted;
  return <div className="mx-3 mb-3 overflow-hidden rounded-2xl bg-white/8 ring-1 ring-white/10 ring-inset @lg:mx-5 @lg:mb-4">
    <div className="flex items-center gap-2 px-3.5 py-2.5 whitespace-nowrap">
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
          <Flame aria-hidden="true" className="size-4" /><span className="@max-lg:sr-only">Combo </span>x{Math.min(streak, 3)}
        </motion.span>}
      </AnimatePresence>
      <span className="ml-auto flex items-center gap-2.5">
        {!progress?.timed && <span className={cn('inline-flex items-center gap-1.5 text-sm text-white/70 tabular-nums', counts && '@max-lg:hidden')}>
          <Timer aria-hidden="true" className="size-4" /><span aria-label={`Tempo ${formatSeconds(seconds)}`}>{formatSeconds(seconds)}</span>
        </span>}
        {progress && counts && <span className="text-sm font-semibold text-white tabular-nums">{progress.done} de {progress.total}<span> {progress.total === 1 ? singular[progress.label] ?? progress.label : progress.label}</span></span>}
      </span>
    </div>
    {progress && <div aria-hidden="true" className="h-1.5 bg-white/12">
      <div className="h-full rounded-r-full bg-signal transition-[width] duration-500 ease-out" style={{ width: `${percent}%` }} />
    </div>}
  </div>;
}
