import { CalendarPlus, MonitorPlay, PencilLine, Play, Trophy } from 'lucide-react';
import { Link } from 'react-router-dom';
import type { DrawSummary } from '@/api';
import { Button } from '@/components/ui/button';

/** What is done with one draw, according to where it stands. */
export function DrawRowActions({ draw, board, busy, onOpen, onShow, onEdit }: {
  draw: DrawSummary; board: string; busy: boolean; onOpen: () => void; onShow: () => void; onEdit: () => void;
}) {
  const waiting = draw.status === 'Scheduled';
  const published = draw.status === 'Published';
  const placed = !!draw.scheduledAt;
  const live = draw.status === 'Running' && !placed;

  return (
    <div className="flex flex-wrap gap-2">
      {waiting && !placed && <Button asChild size="sm" variant="outline"><Link to={board}><CalendarPlus aria-hidden="true" />Pôr em um dia</Link></Button>}
      {live && <Button className="bg-signal text-forest-deep hover:bg-signal/90" onClick={onOpen} size="sm"><Play aria-hidden="true" />Continuar o sorteio</Button>}
      {published && <Button onClick={onOpen} size="sm" variant="outline"><Trophy aria-hidden="true" />Ver ganhadores</Button>}
      {!live && (placed || published) && <Button onClick={onShow} size="sm" variant="outline"><MonitorPlay aria-hidden="true" />Telão</Button>}
      {waiting && <Button disabled={busy} onClick={onEdit} size="sm" variant="ghost"><PencilLine aria-hidden="true" />Editar</Button>}
    </div>
  );
}
