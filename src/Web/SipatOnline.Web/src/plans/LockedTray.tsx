import { LayoutGrid, Play } from 'lucide-react';
import { opsCard } from '@/components/ui/card';
import { cn } from '@/lib/utils';
import { metalButton } from './metal';
import { planOf } from './offers';
import { LockTag } from './PlanPieces';

/** Names of real shelves, out of focus behind the invitation: the list is there, it is only not the plan's. */
const shelf = ['Boa postura no trabalho', 'Pausa que protege', 'Riscos invisíveis', 'Mente em equilíbrio', 'Sono e segurança', 'Direção defensiva', 'Uso do EPI'];

/** The list of videos the board has above its days, on a plan that takes the days as they come. */
export default function LockedTray({ onBuild }: { onBuild: () => void }) {
  return <section aria-label="Lista de vídeos" className={cn(opsCard, 'relative grid gap-3 overflow-hidden p-4')}>
    <div aria-hidden="true" className="flex items-center gap-2 max-[760px]:invisible"><LayoutGrid className="size-4 text-muted-foreground" /><span className="text-base font-extrabold tracking-[-0.01em] text-foreground/60">Lista completa</span></div>
    <ul aria-hidden="true" className="m-0 flex list-none gap-2 overflow-hidden p-0 blur-[2.5px] select-none max-[760px]:invisible">
      {shelf.map(name => <li className="flex h-[4.25rem] w-60 shrink-0 items-center gap-2.5 rounded-[0.875rem] border border-border bg-card py-2 pr-2.5 pl-3 opacity-70" key={name}>
        <span className="grid size-8 shrink-0 place-items-center rounded-full border border-border text-muted-foreground"><Play className="size-3.5 translate-x-px" /></span>
        <span className="grid min-w-0 gap-1"><strong className="text-[0.8125rem] leading-tight">{name}</strong><span className="h-2 w-12 rounded-full bg-muted" /></span>
      </li>)}
    </ul>
    <div className="absolute inset-0 grid place-content-center justify-items-center gap-2.5 bg-card/60 px-4 text-center">
      <p className="m-0 flex flex-wrap items-center justify-center gap-2 text-[0.9375rem] leading-snug font-semibold text-foreground">Trocar os vídeos de cada dia <LockTag lock="grid" /></p>
      <button className={cn('m-0 inline-flex min-h-10 cursor-pointer items-center justify-center rounded-xl border-0 px-5 text-sm font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring', metalButton[planOf('grid')])} onClick={onBuild} type="button">Experimentar montar do meu jeito</button>
    </div>
  </section>;
}
