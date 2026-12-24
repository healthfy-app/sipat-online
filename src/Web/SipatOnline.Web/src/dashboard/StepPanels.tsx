import { ChevronDown } from 'lucide-react';
import { useMemo, useState, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { cn } from '@/lib/utils';
import { trainingEnded, trainingStarted } from '../access/dates';
import type { LearningParticipantProgress } from '../api';
import type { TrainingOption } from '../trainings/useTrainingFilter';
import { dayLabel, periodLabel } from '../trainings/trainingFormat';
import { statusColors } from './statusColors';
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
  // a training's dates are calendar days (UTC midnights, the end exclusive), not instants of Brasília
  if (!training.startsAt) return '';
  return training.endsAt > training.startsAt ? periodLabel(training.startsAt, training.endsAt) : dayLabel(training.startsAt);
}

/** How far the people of each training are; a row opens its training. `audienceOf`: who it is for, when it is known. */
export function TrainingList({ trainings, participation, audienceOf, onOpen }: {
  trainings: readonly TrainingOption[]; participation: readonly LearningParticipantProgress[];
  audienceOf: (id: string) => ReactNode; onOpen: (id: string) => void;
}) {
  const [open, setOpen] = useState<Record<string, boolean>>({});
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
  const groups = useMemo(() => {
    const when = (row: (typeof rows)[number]) => {
      const { startsAt, endsAt } = row.training;
      if (startsAt && !trainingStarted(startsAt)) return 'next';
      return endsAt && trainingEnded(endsAt) ? 'finished' : 'running';
    };
    return (['running', 'next', 'finished'] as const)
      .map(key => ({ key, label: groupLabels[key], rows: rows.filter(row => when(row) === key) }))
      .filter(group => group.rows.length > 0);
  }, [rows]);
  // the finished ones are put away while there is something else to follow; alone, they are what there is
  const [finishedOpen, setFinishedOpen] = useState(false);
  const titled = groups.length > 1;

  const line = (row: (typeof rows)[number]) => {
    const twin = sameName(row.training.title);
    const whom = twin ? audienceOf(row.training.id) : null;
    const when = twin ? period(row.training) : '';
    return (
      <li key={row.training.id}>
        <button className={rowButton} onClick={() => onOpen(row.training.id)} title={`Ver só ${row.training.title}`} type="button">
          <span className="flex flex-wrap items-baseline justify-between gap-x-3 text-sm">
            <span className="min-w-0 break-words font-semibold"><span data-no-translate>{row.training.title}</span>{(whom || when) && <span className="block text-xs font-normal text-muted-foreground">{whom}{whom && when && ' · '}{when}</span>}</span>
            <span className="text-xs tabular-nums text-muted-foreground">{row.completed.toLocaleString('pt-BR')} de {row.people.toLocaleString('pt-BR')} concluíram</span>
          </span>
          <Track parts={splitParts.map(({ key, color }) => ({ key, color, count: row[key] }))} total={row.people} />
          <span className="sr-only">{splitParts.map(({ key, label }) => `${label}: ${row[key]}`).join(', ')}</span>
        </button>
      </li>
    );
  };

  return (
    <div className="grid gap-4">
      {groups.map(group => {
        const folded = titled && group.key === 'finished' && !finishedOpen;
        return (
          <section aria-label={group.label} className="grid gap-1" key={group.key}>
            {titled && (group.key === 'finished'
              ? <button aria-expanded={!folded} className="m-0 flex w-full cursor-pointer items-center gap-1.5 border-0 bg-transparent p-0 text-left text-xs font-semibold uppercase tracking-[0.06em] text-muted-foreground hover:text-foreground"
                onClick={() => setFinishedOpen(!finishedOpen)} type="button">
                <ChevronDown aria-hidden="true" className={cn('size-3.5 transition-transform', folded && '-rotate-90')} />{group.label} ({group.rows.length})
              </button>
              : <h3 className="m-0 text-xs font-semibold uppercase tracking-[0.06em] text-muted-foreground">{group.label} ({group.rows.length})</h3>)}
            {!folded && <ul aria-label={`Andamento: ${group.label}`} className="-mx-2 my-0 grid list-none gap-1 p-0">
              {(open[group.key] ? group.rows : group.rows.slice(0, SHOWN)).map(line)}
            </ul>}
            {!folded && <ShowAll count={group.rows.length} onToggle={() => setOpen({ ...open, [group.key]: !open[group.key] })} open={!!open[group.key]} />}
          </section>
        );
      })}
      <p className="m-0 flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
        {splitParts.map(({ key, label, color }) => <span className="inline-flex items-center gap-1.5" key={key}><span aria-hidden="true" className="size-2 rounded-full" style={{ backgroundColor: color }} />{label}</span>)}
      </p>
    </div>
  );
}

const groupLabels = { running: 'Em andamento', next: 'Próximos', finished: 'Encerrados' } as const;
