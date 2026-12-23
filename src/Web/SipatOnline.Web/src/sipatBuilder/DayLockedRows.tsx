import { CloudUpload, Gamepad2, Plus } from 'lucide-react';
import type { PlanLock } from '@/plans/offers';
import { PlanTag } from '@/plans/PlanPieces';

/** What the plan does not have, where it would be in the day: each row opens its upgrade. */
export default function DayLockedRows({ held, lacks, onLocked }: {
  held: boolean; lacks?: { videos: boolean; games: boolean }; onLocked: (lock: PlanLock) => void;
}) {
  const lockedRow = (lock: PlanLock, plan: 'Prata' | 'Diamante', Icon: typeof Plus, label: string) => <button className="m-0 flex min-h-9 w-full cursor-pointer items-center gap-1.5 rounded-md border border-dashed border-input bg-transparent px-2.5 text-left text-[0.8125rem] font-semibold text-muted-foreground transition-colors hover:border-primary hover:bg-accent hover:text-foreground max-[760px]:order-3 max-[760px]:min-h-12" key={lock} onClick={() => onLocked(lock)} type="button">
    <Icon aria-hidden="true" className="size-4 shrink-0" /><span className="min-w-0 flex-1 truncate">{label}</span><PlanTag compact plan={plan} />
  </button>;
  return <>
    {held && lockedRow('grid', 'Prata', Plus, 'Adicionar vídeo')}
    {lacks?.videos && lockedRow('videos', 'Diamante', CloudUpload, 'Enviar vídeo')}
    {lacks?.games && lockedRow('games', 'Diamante', Gamepad2, 'Adicionar jogo')}
  </>;
}
