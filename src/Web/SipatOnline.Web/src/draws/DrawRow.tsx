import { CalendarPlus, Gift, MonitorPlay, PencilLine, Play, Radio, Trophy } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { DrawSummary } from '@/api';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { drawWhen, untilText } from './drawWords';
import { plural, brasiliaZone } from '@/lib/format';

const tile = 'grid size-12 shrink-0 place-items-center rounded-xl';

/** What stands before a draw: the leaf of the calendar of its day, or where it stands (no day yet, live, drawn). */
function Tile({ draw }: { draw: DrawSummary }) {
  if (draw.status === 'Published') return <span aria-hidden="true" className={`${tile} bg-success-soft text-success`}><Trophy className="size-5" /></span>;
  if (draw.status === 'Running') return <span aria-hidden="true" className={`${tile} relative bg-signal text-forest-deep`}><Radio className="size-5" />
    <span className="absolute -top-1 -right-1 size-3 rounded-full bg-destructive ring-2 ring-card motion-safe:animate-pulse" /></span>;
  if (!draw.scheduledAt) return <span aria-hidden="true" className={`${tile} border border-dashed border-input text-muted-foreground`}><Gift className="size-5" /></span>;
  const at = new Date(draw.scheduledAt);
  return <span aria-hidden="true" className="grid size-12 shrink-0 grid-rows-[auto_1fr] overflow-hidden rounded-xl border border-border bg-card text-center">
    <span className="bg-primary py-0.5 text-[0.625rem] leading-tight font-bold tracking-[0.08em] text-primary-foreground uppercase">{at.toLocaleDateString('pt-BR', { month: 'short', timeZone: brasiliaZone }).replace('.', '')}</span>
    <span className="grid place-items-center text-lg leading-none font-bold tabular-nums">{at.toLocaleDateString('pt-BR', { day: '2-digit', timeZone: brasiliaZone })}</span>
  </span>;
}

/**
 * One draw of a training, in the Sorteios list: its day, its name, where it stands, and what is done with it — the big
 * screen, changing it while it waits, putting it on a day, going on with it, or seeing who won.
 */
export default function DrawRow({ draw, now, board, busy, onOpen, onShow, onEdit }: {
  draw: DrawSummary; now: number; /** The training in Conteúdos, where a draw is put on a day. */ board: string;
  busy: boolean; onOpen: () => void; onShow: () => void; onEdit: () => void;
}) {
  const waiting = draw.status === 'Scheduled';
  const published = draw.status === 'Published';
  const placed = !!draw.scheduledAt;
  const live = draw.status === 'Running' && !placed;
  const until = waiting && draw.scheduledAt ? untilText(draw.scheduledAt, now) : null;
  const details = [
    draw.dayNumber ? `Dia ${draw.dayNumber}` : null,
    draw.scheduledAt ? drawWhen(draw.scheduledAt) : waiting ? (draw.dayNumber ? 'dia sem data' : 'Arraste para um dia em Conteúdos') : null,
    waiting ? (draw.prizes ? plural(draw.prizes, 'prêmio', 'prêmios') : null) : plural(draw.people, 'pessoa na urna', 'pessoas na urna'),
  ].filter(Boolean).join(' · ');

  return <li className="flex flex-wrap items-center gap-3 border-t border-border py-3 first:border-t-0 first:pt-0 last:pb-0">
    <Tile draw={draw} />
    <div className="grid min-w-0 flex-1 basis-56 gap-0.5">
      <span className="flex min-w-0 flex-wrap items-center gap-x-2 gap-y-1">
        <strong className="min-w-0 truncate text-[0.9375rem] font-semibold" data-no-translate={draw.name ? true : undefined}>{draw.name ?? 'Sorteio ao vivo'}</strong>
        {published ? <Badge variant="success">Publicado</Badge>
          : !waiting ? <Badge variant="warning">{live ? 'Ao vivo' : 'Sorteando'}</Badge>
            : placed ? <Badge>Programado</Badge> : <Badge variant="neutral">Sem dia</Badge>}
        {until && <span className="text-xs font-semibold text-primary tabular-nums">{until}</span>}
      </span>
      <span className="text-[0.8125rem] text-muted-foreground tabular-nums">{details}{draw.mode === 'Unit' && <> · <span data-no-translate>{draw.unitNames.join(', ')}</span></>}</span>
    </div>
    <div className="flex flex-wrap gap-2">
      {waiting && !placed && <Button asChild size="sm" variant="outline"><Link to={board}><CalendarPlus aria-hidden="true" />Pôr em um dia</Link></Button>}
      {live && <Button className="bg-signal text-forest-deep hover:bg-signal/90" onClick={onOpen} size="sm"><Play aria-hidden="true" />Continuar o sorteio</Button>}
      {published && <Button onClick={onOpen} size="sm" variant="outline"><Trophy aria-hidden="true" />Ver ganhadores</Button>}
      {!live && (placed || published) && <Button onClick={onShow} size="sm" variant="outline"><MonitorPlay aria-hidden="true" />Telão</Button>}
      {waiting && <Button disabled={busy} onClick={onEdit} size="sm" variant="ghost"><PencilLine aria-hidden="true" />Editar</Button>}
    </div>
  </li>;
}
