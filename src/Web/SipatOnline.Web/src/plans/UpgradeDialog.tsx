import * as DialogPrimitive from '@radix-ui/react-dialog';
import { Check, Gamepad2, LogIn, X } from 'lucide-react';
import { useContext, useEffect, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import type { CompanyPlan } from '@/api';
import { BrandThemeContext } from '@/branding';
import { PlanBadge } from '@/companies/PlanSelect';
import { Button } from '@/components/ui/button';
import { Sparkle } from '@/components/ui/sparkle';
import GameStage from '@/games/GameStage';
import GamePlayer from '@/games/LazyGamePlayer';
import { stage, StageRings } from '@/learning/Stage';
import { offers, type PlanLock } from './offers';
import { usePlan } from './PlanContext';
import { AvailableIn, PlanMedallion, UpgradeButton } from './PlanPieces';
import { sampleGames } from './sampleGames';

/** Where each thing can be gone into and tried, under the banner of the plan that has it. */
const places: Partial<Record<PlanLock, string>> = {
  grid: '/admin/treinamentos/nova?montar=1', stage: '/admin/treinamentos/nova?montar=1', branding: '/admin/appearance', certificate: '/admin/appearance?aba=certificado',
  videos: '/admin/videos', comments: '/admin/comentarios', chat: '/admin/chat', ranking: '/admin/ranking',
};

/**
 * What opens in the place of something the plan does not have: what it is, which plan has it, what else comes with it
 * and the way to get it.
 */
export default function UpgradeDialog({ lock, plan, companyName, onClose }: {
  lock: PlanLock; plan: CompanyPlan | null; companyName: string; onClose: () => void;
}) {
  const theme = useContext(BrandThemeContext);
  const { buys } = usePlan();
  const offer = offers[lock];
  const Icon = offer.icon;
  const navigate = useNavigate();
  const { pathname, search } = useLocation();
  // already there, or trying the board: nothing to go into
  const place = places[lock];
  const inside = !place || pathname === place.split('?')[0] || ((lock === 'grid' || lock === 'stage') && (search.includes('montar=1') || pathname.endsWith('/editar')));
  // a game to try: it takes the screen by itself, and the window comes back when it is over
  const [playing, setPlaying] = useState<number | null>(null);
  const [next, setNext] = useState(0);
  // it opens by state, without a Radix trigger: the focus goes back to what was clicked
  const [returnFocus] = useState(() => document.activeElement as HTMLElement | null);
  useEffect(() => () => { if (returnFocus?.isConnected) returnFocus.focus(); }, [returnFocus]);

  if (playing !== null) {
    const game = sampleGames[playing];
    return <GameStage label={game.title} onClose={() => setPlaying(null)}><GamePlayer module={game} onClose={() => setPlaying(null)} /></GameStage>;
  }

  return <DialogPrimitive.Root onOpenChange={open => { if (!open) onClose(); }} open>
    <DialogPrimitive.Portal>
      <DialogPrimitive.Overlay className="fixed inset-0 z-[60] bg-[rgb(8_26_21/0.55)] backdrop-blur-[3px] animate-overlay-in" data-slot="dialog-overlay" style={theme} />
      <DialogPrimitive.Content
        className="fixed top-1/2 left-1/2 z-[60] grid max-h-[calc(100dvh-2rem)] w-[min(31rem,calc(100vw-2rem))] -translate-x-1/2 -translate-y-1/2 grid-rows-[minmax(0,1fr)] overflow-hidden rounded-3xl bg-card text-card-foreground shadow-overlay outline-none animate-dialog-in"
        data-slot="dialog"
        onCloseAutoFocus={event => event.preventDefault()}
        onOpenAutoFocus={event => {
          const target = (event.currentTarget as HTMLElement | null)?.querySelector<HTMLElement>('[data-autofocus]');
          if (target) { event.preventDefault(); target.focus({ preventScroll: true }); }
        }}
        style={theme}
      >
        <div className="min-h-0 overflow-y-auto">
          <header className={`${stage} grid gap-4 px-6 pt-6 pb-7 max-sm:px-5`}>
            <StageRings />
            <Sparkle className="absolute top-7 right-20 size-3 text-signal opacity-0 motion-safe:animate-twinkle" />
            <Sparkle className="absolute right-10 bottom-8 size-2 text-mint opacity-0 motion-safe:animate-twinkle [animation-delay:900ms]" />
            <div className="flex items-start gap-4">
              <PlanMedallion plan={offer.from} />
              <div className="grid min-w-0 flex-1 gap-0.5 self-center">
                <span className="text-xs font-semibold tracking-[0.08em] text-mint uppercase">Plano {offer.from}</span>
                <span className="flex items-center gap-1.5 text-sm font-medium text-white/80"><Icon aria-hidden="true" className="size-4 shrink-0" />{offer.name}</span>
              </div>
              <DialogPrimitive.Close aria-label="Fechar" className="-mt-1.5 -mr-2 m-0 grid size-10 min-h-10 shrink-0 cursor-pointer place-items-center rounded-full border-0 bg-transparent p-0 text-white/75 transition-colors hover:bg-white/12 hover:text-white focus-visible:outline-2 focus-visible:outline-white">
                <X className="size-5" />
              </DialogPrimitive.Close>
            </div>
            <div className="grid gap-2.5">
              <AvailableIn plan={offer.from} />
              <DialogPrimitive.Title className="m-0 text-[1.625rem] leading-[1.15] font-semibold tracking-[-0.02em] text-balance text-white max-sm:text-2xl">{offer.title}</DialogPrimitive.Title>
              <DialogPrimitive.Description className="m-0 text-[0.9375rem] leading-relaxed text-white/80">{offer.text}</DialogPrimitive.Description>
            </div>
          </header>

          <div className="grid gap-5 px-6 pt-5 pb-6 max-sm:px-5">
            <ul className="m-0 grid list-none gap-2.5 p-0">
              {offer.points.map(point => <li className="flex items-start gap-2.5 text-[0.9375rem] leading-snug" key={point}>
                <span aria-hidden="true" className="mt-px grid size-5 shrink-0 place-items-center rounded-full bg-success-soft text-success"><Check className="size-3.5" strokeWidth={3} /></span>
                {point}
              </li>)}
            </ul>

            <div className="grid gap-2.5">
              <UpgradeButton className="w-full" companyName={companyName} plan={offer.from}>Fazer upgrade para o {offer.from}</UpgradeButton>
              {lock === 'games' && <Button className="h-11 min-h-11 w-full rounded-xl" onClick={() => { setPlaying(next); setNext((next + 1) % sampleGames.length); }} variant="outline"><Gamepad2 /> {next === 0 ? 'Jogar um exemplo' : 'Jogar outro exemplo'}</Button>}
              {!inside && place && <Button className="h-11 min-h-11 w-full rounded-xl" onClick={() => { onClose(); navigate(place); }} variant="outline"><LogIn /> Entrar e experimentar</Button>}
              <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
                {plan && <p className="m-0 flex items-center gap-2 text-[0.8125rem] text-muted-foreground">Seu plano hoje <PlanBadge plan={plan} /></p>}
                {buys && <Link className="rounded-sm text-[0.8125rem] font-semibold text-primary underline-offset-4 hover:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring" onClick={onClose} to="/admin/plano">Comparar os planos</Link>}
              </div>
            </div>
          </div>
        </div>
      </DialogPrimitive.Content>
    </DialogPrimitive.Portal>
  </DialogPrimitive.Root>;
}
