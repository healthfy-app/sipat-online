import { useDraggable } from '@dnd-kit/core';
import { Gift, Plus, Trophy } from 'lucide-react';
import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { listScheduledDraws, saveScheduledDraw, type Draw } from '@/api';
import DrawEditor from '@/draws/editor/DrawEditor';
import { cn } from '@/lib/utils';
import type { DaySlots } from '@/sipatBuilder/model';
import { plural } from '@/lib/format';
import { getErrorMessage } from '@/lib/errorMessage';

const card = 'flex h-16 w-60 items-center gap-2.5 rounded-[0.875rem] border bg-card py-2 pr-2.5 pl-3 short:h-12';
const where = (draw: Draw, word: string) => (draw.day ? `${word} ${draw.day.number} · ${draw.time}` : `Sem dia · ${draw.time}`);

function Face({ draw, word }: { draw: Draw; word: string }) {
  const done = draw.status !== 'Scheduled';
  return <>
    <span aria-hidden="true" className={cn('grid size-8 shrink-0 place-items-center rounded-full', done ? 'bg-success-soft text-success' : 'bg-signal text-forest-deep')}>
      {done ? <Trophy className="size-4" /> : <Gift className="size-4" />}
    </span>
    <div className="grid min-w-0 flex-1 gap-0.5">
      <strong className="truncate text-[0.8125rem] leading-tight" data-no-translate title={draw.name ?? ''}>{draw.name}</strong>
      <span className="truncate text-xs tabular-nums text-muted-foreground">{done ? 'Sorteado' : where(draw, word)} · {plural(draw.prizes, 'prêmio', 'prêmios')}</span>
    </div>
  </>;
}

/** A draw in the list of Conteúdos: one that waits drags onto a day; a click opens it. */
function DrawCard({ draw, word, onOpen }: { draw: Draw; word: string; onOpen: () => void }) {
  const waits = draw.status === 'Scheduled';
  const { attributes, listeners, setNodeRef, isDragging } = useDraggable({ id: `draw:${draw.id}`, data: { draw }, disabled: !waits });
  return <div aria-label={waits ? `Arrastar o sorteio ${draw.name}` : `Sorteio ${draw.name}, já sorteado`} ref={setNodeRef} {...attributes} {...listeners} onClick={waits ? onOpen : undefined}
    className={cn(card, 'transition-[border-color,box-shadow,transform]', waits ? 'cursor-grab touch-none border-signal hover:-translate-y-0.5 hover:shadow-card active:cursor-grabbing motion-reduce:hover:translate-y-0' : 'border-border opacity-75',
      draw.day ? '' : 'border-dashed', isDragging && 'opacity-40')}>
    <Face draw={draw} word={word} />
  </div>;
}

/**
 * The draws of a training in its board in Conteúdos (where the company has the draw on and the training was saved): the
 * list beside Vídeos and Jogos, from where a draw is dragged onto a day, and, under each day's name, the draws of that day.
 */
export function useDayDraws({ sipatId, days, word, enabled }: { sipatId: string | null | undefined; days: DaySlots[]; word: string; enabled: boolean }) {
  const [draws, setDraws] = useState<Draw[] | null>(null);
  const [open, setOpen] = useState<{ draw: Draw | null; dayId: string | null } | null>(null);
  const [note, setNote] = useState('');
  const load = useCallback(() => {
    if (!sipatId || !enabled) { setDraws(null); return; }
    // a company with the draw off answers with a refusal: nothing shows
    listScheduledDraws(sipatId).then(setDraws, () => setDraws(null));
  }, [sipatId, enabled]);
  useEffect(load, [load]);

  /** A draw dropped on a day goes to that day, keeping its hour, its rules and its prizes. */
  const drop = (draw: Draw, index: number) => {
    const day = days[index];
    if (!sipatId || draw.status !== 'Scheduled' || (!!day?.id && draw.day?.id === day.id)) return;
    if (!day?.id || !day.date) { setNote(`Salve o ${word.toLowerCase()} e dê uma data a ele antes de pôr um sorteio.`); return; }
    setNote('');
    saveScheduledDraw({
      sipatEventId: sipatId, id: draw.id, name: draw.name ?? '', dayId: day.id, time: draw.time ?? '16:00', mode: draw.mode, rule: draw.rule, chances: draw.chances,
      unitIds: draw.unitIds, prizeNames: draw.prizeList.map(prize => prize.name ?? ''), prizePhotos: draw.prizeList.map(prize => (prize.photo ? `keep:${prize.prize}` : null)),
    }).then(load, failure => setNote(getErrorMessage(failure, 'Não foi possível pôr o sorteio neste dia.')));
  };
  const preview = (draw: Draw): ReactNode => <div className={cn(card, 'rotate-[-2deg] scale-[1.03] cursor-grabbing border-signal shadow-overlay motion-reduce:rotate-0 motion-reduce:scale-100')}><Face draw={draw} word={word} /></div>;
  const editor = open && sipatId && <DrawEditor dayId={open.dayId} draw={open.draw} onChanged={() => { setOpen(null); load(); }} onClose={() => setOpen(null)} training={{ id: sipatId, title: '' }} />;

  const tray = draws && sipatId ? {
    count: draws.length,
    body: <div className="grid gap-1.5">
      <ul className="m-0 -mx-1.5 -mt-1.5 flex list-none gap-2 overflow-x-auto px-1.5 pt-1.5 pb-2 [scrollbar-width:thin]">
        <li className="shrink-0"><button className={cn(card, 'm-0 cursor-pointer justify-center border-dashed border-input bg-transparent text-sm font-semibold text-primary transition-colors hover:border-primary hover:bg-accent')}
          onClick={() => setOpen({ draw: null, dayId: null })} type="button"><Plus aria-hidden="true" className="size-4" />Novo sorteio</button></li>
        {draws.map(draw => <li className="shrink-0" key={draw.id}><DrawCard draw={draw} onOpen={() => setOpen({ draw, dayId: null })} word={word} /></li>)}
      </ul>
      {note && <p className="m-0 text-xs font-medium text-destructive" role="alert">{note}</p>}
    </div>,
  } : undefined;

  const slot = (index: number): ReactNode => {
    const day = days[index];
    if (!draws || !sipatId || !day) return null;
    // a day not saved yet has no id, and a draw without a day has none either: the two must not match
    const mine = day.id ? draws.filter(draw => draw.day?.id === day.id) : [];
    const can = !!day.id && !!day.date;
    return <div className="grid gap-1" data-part="draws">
      {mine.map(draw => {
        const done = draw.status !== 'Scheduled';
        return <button className={cn('m-0 flex min-h-8 w-full items-center gap-1.5 rounded-md border px-2 py-1 text-left text-xs font-semibold transition-colors',
          done ? 'cursor-default border-success/40 bg-success/10 text-success' : 'cursor-pointer border-signal/60 bg-signal/15 text-gold-587 hover:bg-signal/30 dark:text-signal')}
          disabled={done} key={draw.id} onClick={() => setOpen({ draw, dayId: day.id ?? null })} title={done ? 'Sorteio feito: os ganhadores estão na tela Sorteios' : 'Abrir o sorteio'} type="button">
          {done ? <Trophy aria-hidden="true" className="size-3.5 shrink-0" /> : <Gift aria-hidden="true" className="size-3.5 shrink-0" />}
          <span className="min-w-0 flex-1 truncate" data-no-translate>{draw.name}</span>
          <span className="shrink-0 tabular-nums opacity-80">{draw.time}</span>
        </button>;
      })}
      <button className="m-0 flex min-h-8 w-full cursor-pointer items-center justify-center gap-1 rounded-md border border-dashed border-border bg-transparent px-2 py-1 text-xs font-medium text-muted-foreground transition-colors hover:border-primary hover:text-primary disabled:cursor-not-allowed disabled:opacity-60"
        disabled={!can} onClick={() => day.id && setOpen({ draw: null, dayId: day.id })}
        title={can ? 'Criar um sorteio neste dia' : 'Salve o dia e dê uma data a ele para pôr um sorteio'} type="button">
        <Plus aria-hidden="true" className="size-3.5" />Sorteio
      </button>
    </div>;
  };
  // the window of a draw belongs to the board, not to the first day: a training without days opens it too
  return { slot, tray, drop, preview, editor };
}
