import { DndContext, DragOverlay, MouseSensor, TouchSensor, useDndContext, useDroppable, useSensor, useSensors, type Announcements, type DragEndEvent, type DragStartEvent } from '@dnd-kit/core';
import { ArrowDown, ArrowRight, Handshake, Redo2, ShoppingCart } from 'lucide-react';
import { useReducedMotion } from 'motion/react';
import { useState } from 'react';
import { cn } from '@/lib/utils';
import { CardFace, LifecycleCard } from './LifecycleCard';
import { stageLooks, type LifeCompany } from './lifecycleLook';
import { lifecycleMove, type Move } from './lifecycleMoves';
import type { Stage } from './lifecycleStage';

/** How many cards a box shows before "+N", which opens the list of that stage. */
const shownCards = 5;

const dropId = (stage: Stage) => `stage:${stage}`;
const stageOf = (id: unknown): Stage | null => (typeof id === 'string' && id.startsWith('stage:') ? id.slice(6) as Stage : null);

/**
 * The flow of a company's life: bought on the site or sold by hand, it waits for the operation (a boleto), is open (and
 * near its end in the last seven days), is closed (only its administrator reads) and is opened again by "Fazer outra
 * SIPAT". Beside it, the ones with no term and the inactive ones. A card carried to another box asks before it moves;
 * the boxes that do not take it fade while it is carried.
 */
export default function LifecycleFlow({ groups, today, onStage, onOpen, onMove }: {
  groups: Record<Stage, LifeCompany[]>; today: string;
  onStage: (stage: Stage) => void; onOpen: (life: LifeCompany) => void; onMove: (life: LifeCompany, move: Move) => void;
}) {
  const [carried, setCarried] = useState<LifeCompany | null>(null);
  const reduced = useReducedMotion();
  // a click opens the summary: the mouse carries only after a few pixels, a finger after holding a moment, so the page still scrolls
  const sensors = useSensors(useSensor(MouseSensor, { activationConstraint: { distance: 6 } }), useSensor(TouchSensor, { activationConstraint: { delay: 250, tolerance: 6 } }));
  const lifeOf = (data: unknown) => (data as { life?: LifeCompany } | undefined)?.life ?? null;

  const moveOf = (data: unknown, id: unknown) => {
    const life = lifeOf(data);
    const to = stageOf(id);
    // a card let go on its own box goes back: Prorrogar is chosen in the summary
    return life && to && to !== life.stage ? lifecycleMove({ ...life.company, entry: life.entry?.entry }, today, to) : null;
  };
  const onDragStart = ({ active }: DragStartEvent) => setCarried(lifeOf(active.data.current));
  const onDragEnd = ({ active, over }: DragEndEvent) => {
    setCarried(null);
    const life = lifeOf(active.data.current);
    const move = moveOf(active.data.current, over?.id);
    // the card goes back to its box at once: it only changes box after the server said yes and the list is read again
    if (life && move) onMove(life, move);
  };
  const name = (data: unknown) => lifeOf(data)?.company.name ?? 'A empresa';
  const box = (id: unknown) => { const stage = stageOf(id); return stage ? stageLooks[stage].box : null; };
  const announcements: Announcements = {
    onDragStart: ({ active }) => `Carregando ${name(active.data.current)}. Leve até outra etapa e solte.`,
    onDragOver: ({ active, over }) => (box(over?.id) ? `${name(active.data.current)} sobre ${box(over?.id)}.` : `${name(active.data.current)} fora das etapas.`),
    onDragEnd: ({ active, over }) => (moveOf(active.data.current, over?.id)
      ? `${name(active.data.current)} solta em ${box(over?.id)}. Confirme na janela.`
      : `${name(active.data.current)} voltou. Nada mudou.`),
    onDragCancel: ({ active }) => `${name(active.data.current)} voltou. Nada mudou.`,
  };
  const boxOf = (stage: Stage, className?: string) =>
    <StageBox className={className} companies={groups[stage]} onOpen={onOpen} onStage={onStage} stage={stage} today={today} />;

  return <DndContext accessibility={{ announcements }} onDragCancel={() => setCarried(null)} onDragEnd={onDragEnd} onDragStart={onDragStart} sensors={sensors}>
    <DragOverlay dropAnimation={reduced ? null : { duration: 180, easing: 'cubic-bezier(0.2, 0, 0, 1)' }}>
      {carried && <CardFace className="w-64 rotate-1 shadow-card-hover motion-reduce:rotate-0" life={carried} />}
    </DragOverlay>
    <div className="grid gap-6">
      <section aria-label="O fluxo de uma empresa" className="grid items-start gap-3 min-[1180px]:grid-cols-[minmax(8.5rem,0.6fr)_auto_1fr_auto_1fr_auto_1fr]">
        <Start />
        <Arrow />
        {boxOf('waiting')}
        <Arrow />
        <div className="grid min-w-0 gap-2">
          {boxOf('open')}
          <p className="m-0 flex items-center justify-center gap-1.5 text-xs font-medium text-muted-foreground"><ArrowDown aria-hidden="true" className="size-3.5" />nos últimos 7 dias</p>
          {boxOf('soon')}
        </div>
        <Arrow />
        <div className="grid min-w-0 gap-2">
          {boxOf('closed')}
          <p className="m-0 flex items-center justify-center gap-1.5 rounded-full border border-dashed border-border px-3 py-1.5 text-xs font-semibold text-foreground">
            <Redo2 aria-hidden="true" className="size-3.5 -scale-x-100" />Fazer outra SIPAT volta para Aberta
          </p>
        </div>
      </section>
      <section aria-label="Fora do fluxo" className="grid gap-3">
        <h2 className="m-0 text-xs font-bold uppercase tracking-[0.08em] text-muted-foreground">Fora do fluxo</h2>
        <div className="grid gap-3 sm:grid-cols-2">{boxOf('noTerm')}{boxOf('inactive')}</div>
      </section>
    </div>
  </DndContext>;
}

/** Where every company comes from: it is not a stage, and takes no card. */
function Start() {
  return <div className="grid content-start gap-2 rounded-xl border border-dashed border-border px-4 py-4 text-sm">
    <span className="flex items-center gap-2 font-semibold"><ShoppingCart aria-hidden="true" className="size-4 text-muted-foreground" />Compra no site</span>
    <span className="flex items-center gap-2 font-semibold"><Handshake aria-hidden="true" className="size-4 text-muted-foreground" />Venda direta</span>
  </div>;
}

function Arrow() {
  return <span aria-hidden="true" className="grid place-items-center text-muted-foreground min-[1180px]:mt-9">
    <ArrowRight className="size-5 max-[1179px]:rotate-90" />
  </span>;
}

/** One stage: its colour on top, its name and count (a click opens the list of it), and its first cards. */
function StageBox({ stage, companies, today, onStage, onOpen, className }: {
  stage: Stage; companies: LifeCompany[]; today: string; onStage: (stage: Stage) => void; onOpen: (life: LifeCompany) => void; className?: string;
}) {
  const look = stageLooks[stage];
  const { active } = useDndContext();
  const carried = (active?.data.current as { life?: LifeCompany } | undefined)?.life ?? null;
  const takes = !!carried && carried.stage !== stage && lifecycleMove({ ...carried.company, entry: carried.entry?.entry }, today, stage) !== null;
  // every box listens; the one that does not take the card only fades, and a drop on it changes nothing
  const { setNodeRef, isOver } = useDroppable({ id: dropId(stage) });
  const hidden = companies.length - shownCards;

  return <section aria-label={`${look.box}: ${companies.length}`} className={cn(
    'relative grid min-w-0 content-start gap-3 overflow-hidden rounded-xl bg-card p-3 pt-4 shadow-card transition-[opacity,box-shadow,filter] duration-150',
    carried && !takes && carried.stage !== stage && 'opacity-40 saturate-50',
    takes && 'ring-2 ring-primary/25', takes && isOver && 'ring-primary shadow-card-hover', className,
  )} ref={setNodeRef}>
    <span aria-hidden="true" className={cn('absolute inset-x-0 top-0 h-1.5', look.bar)} />
    <button className="m-0 flex w-full cursor-pointer items-start justify-between gap-3 rounded-md border-0 bg-transparent p-0 text-left focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring"
      onClick={() => onStage(stage)} title="Ver na lista" type="button">
      <span className="grid min-w-0 gap-0.5">
        <span className="text-[0.9375rem] font-semibold leading-snug">{look.box}</span>
        <span className="text-xs leading-snug text-muted-foreground">{look.hint}</span>
      </span>
      <strong className="text-2xl font-semibold tabular-nums tracking-tight">{companies.length}</strong>
    </button>
    {companies.length > 0 && <ul aria-label={look.box} className="m-0 grid list-none gap-1.5 p-0">
      {companies.slice(0, shownCards).map(life => <LifecycleCard key={life.company.id} life={life} movable onOpen={onOpen} />)}
    </ul>}
    {hidden > 0 && <button className="m-0 w-fit cursor-pointer rounded-md border-0 bg-transparent px-1 py-0.5 text-sm font-semibold text-primary hover:underline focus-visible:outline-2 focus-visible:outline-ring"
      onClick={() => onStage(stage)} type="button">+{hidden} {hidden === 1 ? 'empresa' : 'empresas'}</button>}
  </section>;
}
