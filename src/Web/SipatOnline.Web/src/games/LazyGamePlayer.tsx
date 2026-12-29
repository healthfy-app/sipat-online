import { lazy, Suspense } from 'react';
import type { GameModule } from '@/api';
import { reloadForNewVersion } from '@/lib/newVersion';
import type { GameOutcome, GameResult } from './gameKit';

// The games bring motion and dnd-kit; download them only when an activity opens.
const GamePlayer = lazy(() => import('./GamePlayer').catch(reloadForNewVersion));

export default function LazyGamePlayer({ module, onClose, onFinished, onReact }: {
  module: GameModule; onClose: (outcome?: GameOutcome) => void;
  /** Where the game is really played: each try that ends, with the best result so far (see GamePlayer). */
  onFinished?: (best: GameResult) => void;
  onReact?: (liked: boolean | null) => void;
}) {
  return <Suspense fallback={<div aria-busy="true" className="my-auto flex items-center justify-between gap-3 rounded-3xl bg-forest px-5 py-4 font-rank text-[0.9375rem] text-white/75 shadow-overlay">
    <span role="status">Carregando atividade…</span>
    <button className="m-0 inline-flex min-h-10 cursor-pointer items-center rounded-full border-0 bg-transparent px-3.5 font-display text-[0.9375rem] font-medium text-white/75 transition-colors hover:bg-white/10 hover:text-white"
      onClick={() => onClose('skipped')} type="button">Pular</button>
  </div>}>
    <GamePlayer module={module} onClose={onClose} onFinished={onFinished} onReact={onReact} />
  </Suspense>;
}
