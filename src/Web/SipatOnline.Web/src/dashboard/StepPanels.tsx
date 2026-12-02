import { useMemo, useState } from 'react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import type { LearningParticipantProgress } from '../api';
import type { TrainingOption } from '../trainings/useTrainingFilter';
import { formatShortDate, statusColors } from './companyDashboardData';
import { trainingSplit, type Step } from './whereAreThey';

const SHOWN = 8;
const stepColors: Record<Step['kind'], string> = {
  'not-started': statusColors['not-started'], day: statusColors['in-progress'], waiting: statusColors['no-tracks'], completed: statusColors.completed,
};
const splitParts = [
  { key: 'completed', label: 'Concluíram', color: statusColors.completed },
  { key: 'inProgress', label: 'Em andamento', color: statusColors['in-progress'] },
  { key: 'notStarted', label: 'Não começaram', color: statusColors['not-started'] },
] as const;
const rowButton = 'm-0 grid w-full cursor-pointer gap-1.5 rounded-md border-0 bg-transparent px-2 py-1.5 text-left text-foreground hover:bg-muted/60 disabled:cursor-default disabled:hover:bg-transparent';

function Track({ parts, total }: { parts: { key: string; count: number; color: string }[]; total: number }) {
  return (
    <span aria-hidden="true" className="flex h-2 overflow-hidden rounded-full bg-muted">
      {parts.map(part => <span key={part.key} style={{ width: `${total > 0 ? (part.count / total) * 100 : 0}%`, backgroundColor: part.color }} />)}
    </span>
  );
}

function ShowAll({ count, open, onToggle }: { count: number; open: boolean; onToggle: () => void }) {
  if (count <= SHOWN) return null;
  return <Button className="justify-self-start" onClick={onToggle} size="sm" variant="ghost">{open ? 'Ver menos' : `Ver todos (${count})`}</Button>;
}

/** Where each person is in the training on screen; a step chosen shows only its people in the table below. */
export function StepList({ steps, selected, onSelect }: { steps: readonly Step[]; selected: string | null; onSelect: (key: string | null) => void }) {
  const [open, setOpen] = useState(false);
  const total = steps.reduce((sum, step) => sum + step.people.size, 0);
  // the two ends are always in sight: only days in the middle are put away
  const shown = open || steps.length <= SHOWN ? steps : [...steps.slice(0, SHOWN - 1), steps[steps.length - 1]];
  return (
    <div className="grid gap-2">
      <ul aria-label="Pessoas em cada etapa" className="-mx-2 my-0 grid list-none gap-1 p-0">
        {shown.map(step => (
          <li key={step.key}>
            <button aria-pressed={selected === step.key} className={cn(rowButton, selected === step.key && 'bg-muted')} disabled={step.people.size === 0}
              onClick={() => onSelect(selected === step.key ? null : step.key)} type="button">
              <span className="flex items-baseline justify-between gap-3 text-sm">
                <span className="min-w-0 break-words">{step.label}</span>
                <strong className="font-semibold tabular-nums">{step.people.size.toLocaleString('pt-BR')}</strong>
              </span>
              <Track parts={[{ key: step.key, count: step.people.size, color: stepColors[step.kind] }]} total={total} />
            </button>
          </li>
        ))}
      </ul>
      <ShowAll count={steps.length} onToggle={() => setOpen(!open)} open={open} />
    </div>
  );
}

function period(training: TrainingOption) {
  const [from, to] = [formatShortDate(training.startsAt || null), formatShortDate(training.endsAt || null)];
  return from === '—' ? '' : from === to ? from : `${from} a ${to}`;
}

/** How far the people of each training are; a row opens its training. `audienceOf`: who it is for, when it is known. */
export function TrainingList({ trainings, participation, audienceOf, onOpen }: {
  trainings: readonly TrainingOption[]; participation: readonly LearningParticipantProgress[];
  audienceOf: (id: string) => string | null; onOpen: (id: string) => void;
}) {
  const [open, setOpen] = useState(false);
  const rows = useMemo(() => {
    const byTraining = new Map<string, LearningParticipantProgress[]>();
    for (const row of participation) {
      if (!row.sipatEventId) continue;
      const list = byTraining.get(row.sipatEventId);
      if (list) list.push(row); else byTraining.set(row.sipatEventId, [row]);
    }
    return trainings.filter(item => byTraining.has(item.id)).map(training => ({ training, ...trainingSplit(byTraining.get(training.id)!) }));
  }, [participation, trainings]);
  const sameName = (title: string) => rows.filter(row => row.training.title === title).length > 1;

  return (
    <div className="grid gap-3">
      <ul aria-label="Andamento de cada treinamento" className="-mx-2 my-0 grid list-none gap-1 p-0">
        {(open ? rows : rows.slice(0, SHOWN)).map(row => {
          const detail = sameName(row.training.title) ? [audienceOf(row.training.id), period(row.training)].filter(Boolean).join(' · ') : '';
          return (
            <li key={row.training.id}>
              <button className={rowButton} onClick={() => onOpen(row.training.id)} title={`Ver só ${row.training.title}`} type="button">
                <span className="flex flex-wrap items-baseline justify-between gap-x-3 text-sm">
                  <span className="min-w-0 break-words font-semibold">{row.training.title}{detail && <span className="block text-xs font-normal text-muted-foreground">{detail}</span>}</span>
                  <span className="text-xs tabular-nums text-muted-foreground">{row.completed.toLocaleString('pt-BR')} de {row.people.toLocaleString('pt-BR')} concluíram</span>
                </span>
                <Track parts={splitParts.map(({ key, color }) => ({ key, color, count: row[key] }))} total={row.people} />
                <span className="sr-only">{splitParts.map(({ key, label }) => `${label}: ${row[key]}`).join(', ')}</span>
              </button>
            </li>
          );
        })}
      </ul>
      <p className="m-0 flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
        {splitParts.map(({ key, label, color }) => <span className="inline-flex items-center gap-1.5" key={key}><span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: color }} />{label}</span>)}
      </p>
      <ShowAll count={rows.length} onToggle={() => setOpen(!open)} open={open} />
    </div>
  );
}
