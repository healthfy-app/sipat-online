import { CalendarClock, Gift, MonitorPlay, Play, Trophy } from 'lucide-react';
import type { DrawSummary } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { drawWhen, plural, untilText } from './drawWords';

/**
 * One draw of a training, in the Sorteios list: its name, where it stands, when (in Brasília) and for whom, and its own
 * buttons — the winners, the big screen, or going on with it — so a training with many draws says which is which.
 */
export default function DrawRow({ draw, now, onOpen, onShow }: {
  draw: DrawSummary; now: number; onOpen: () => void; onShow: () => void;
}) {
  const scheduled = draw.status === 'Scheduled';
  const published = draw.status === 'Published';
  const until = scheduled && draw.scheduledAt ? untilText(draw.scheduledAt, now) : null;
  const details = [
    draw.dayNumber ? `Dia ${draw.dayNumber}` : null,
    draw.scheduledAt ? drawWhen(draw.scheduledAt) : null,
    scheduled ? (draw.prizes ? plural(draw.prizes, 'prêmio', 'prêmios') : null) : plural(draw.people, 'pessoa na urna', 'pessoas na urna'),
    draw.mode === 'Unit' ? draw.unitNames.join(', ') : null,
  ].filter(Boolean).join(' · ');

  return <li className={cn('flex flex-wrap items-center gap-3 rounded-md border px-3 py-2.5 transition-colors',
    published ? 'border-success/25 bg-success/5' : 'border-signal/40 bg-signal/10')}>
    <span aria-hidden="true" className={cn('grid size-9 shrink-0 place-items-center rounded-md',
      published ? 'bg-success/15 text-success' : 'bg-signal/30 text-[#5a4a00] dark:text-signal')}>
      {published ? <Trophy className="size-4.5" /> : scheduled ? <Gift className="size-4.5" /> : <Play className="size-4.5" />}
    </span>
    <div className="grid min-w-0 flex-1 basis-56 gap-0.5">
      <span className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
        <strong className="min-w-0 truncate text-sm font-semibold">{draw.name ?? (scheduled ? 'Sorteio programado' : 'Sorteio avulso')}</strong>
        {published ? <Badge variant="success">Publicado</Badge>
          : scheduled ? <Badge variant="warning"><CalendarClock aria-hidden="true" className="size-3" />Programado</Badge>
            : <Badge variant="warning">Em andamento</Badge>}
        {until && <span className="text-xs font-semibold text-primary tabular-nums">{until}</span>}
      </span>
      <span className="text-xs text-muted-foreground tabular-nums">{details}</span>
    </div>
    <div className="flex flex-wrap gap-2">
      {published && <Button onClick={onOpen} size="sm" variant="outline"><Trophy aria-hidden="true" />Ver ganhadores</Button>}
      {draw.status === 'Running'
        ? <Button className="bg-signal text-[#0b241f] hover:bg-signal/90" onClick={onOpen} size="sm"><Play aria-hidden="true" />Continuar o sorteio</Button>
        : <Button onClick={onShow} size="sm" variant="outline"><MonitorPlay aria-hidden="true" />Telão</Button>}
    </div>
  </li>;
}
