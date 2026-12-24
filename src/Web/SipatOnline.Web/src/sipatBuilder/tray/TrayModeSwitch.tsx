import { Film, Gamepad2, Gift, Layers } from 'lucide-react';
import { cn } from '@/lib/utils';
import type { TrayMode } from './trayModes';

/** What to put on the days, and how many of each there are. A kind with no count is not offered. */
export default function TrayModeSwitch({ canCustomizeGrid, current, videos, subjects, games, draws, onMode }: {
  canCustomizeGrid: boolean; current: TrayMode | 'subjects'; videos: number; subjects: number; games: number | undefined; draws: number | undefined; onMode: (mode: TrayMode) => void;
}) {
  return (
    <div aria-label="O que pôr nos dias" className="inline-flex shrink-0 items-center gap-0.5 rounded-full bg-muted p-1" role="group">
      {([canCustomizeGrid ? ['videos', Film, 'Vídeos', videos] : ['videos', Layers, 'Assuntos', subjects], ...(games !== undefined ? [['games', Gamepad2, 'Jogos', games]] : []), ...(draws !== undefined ? [['draws', Gift, 'Sorteios', draws]] : [])] as [TrayMode, typeof Film, string, number][]).map(([value, Icon, label, count]) =>
        <button aria-pressed={(current === 'subjects' ? 'videos' : current) === value} className={cn('inline-flex h-8 min-h-0 cursor-pointer items-center gap-1.5 rounded-full border-0 px-3.5 text-sm font-bold transition-[background-color,color,box-shadow] duration-150',
          (current === 'subjects' ? 'videos' : current) === value ? 'bg-card text-foreground shadow-card' : 'bg-transparent text-muted-foreground hover:text-foreground')}
        key={value} onClick={() => onMode(value)} type="button">
          <Icon aria-hidden="true" className="size-4" />{label}
          <span className="text-xs font-semibold tabular-nums text-muted-foreground">{count}</span>
        </button>)}
    </div>
  );
}
