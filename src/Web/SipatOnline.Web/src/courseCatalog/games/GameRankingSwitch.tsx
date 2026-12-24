import { Trophy } from 'lucide-react';
import { cn } from '@/lib/utils';

export default function GameRankingSwitch({ checked, onChange }: { checked: boolean; onChange: (checked: boolean) => void }) {
  return (
    <label className={cn(
      'flex cursor-pointer items-center gap-3 rounded-lg border px-3.5 py-2.5 transition-colors focus-within:ring-2 focus-within:ring-ring',
      checked ? 'border-gold-192 bg-warning-soft' : 'border-border hover:bg-muted/60',
    )}>
      <Trophy aria-hidden="true" className={cn('size-4 shrink-0 transition-colors', checked ? 'text-warning' : 'text-muted-foreground')} />
      <span className="grid min-w-0 flex-1">
        <span className="text-sm font-semibold">Vale para o ranking</span>
        <span className="text-[0.8125rem] text-muted-foreground">Os pontos deste jogo entram no ranking da empresa.</span>
      </span>
      <input checked={checked} className="peer sr-only" id="game-module-ranking" onChange={(event) => onChange(event.target.checked)} type="checkbox" />
      <span aria-hidden="true" className="relative h-6 w-11 shrink-0 rounded-full bg-moss-142 transition-colors peer-checked:bg-primary after:absolute after:top-0.5 after:left-0.5 after:size-5 after:rounded-full after:bg-white after:shadow-sm after:transition-transform peer-checked:after:translate-x-5" />
    </label>
  );
}
