import type { TeamUnit } from '@/api';
import { inWords, peopleOf } from './delegation';

function UnitBox({ unit, checked, hint, onToggle }: { unit: TeamUnit; checked: boolean; hint: string; onToggle: () => void }) {
  return <label className="m-0 flex min-h-11 cursor-pointer items-center gap-2.5 rounded-md px-2 py-1.5 text-sm leading-snug hover:bg-muted">
    <input checked={checked} className="size-4 shrink-0 accent-primary" onChange={onToggle} type="checkbox" />
    <span className="grid min-w-0 flex-1">
      <strong className="font-semibold [overflow-wrap:anywhere]" data-no-translate>{unit.name}</strong>
      <span className="text-xs text-muted-foreground">{hint}</span>
    </span>
    <span className="shrink-0 text-xs tabular-nums text-muted-foreground">{peopleOf(unit)}</span>
  </label>;
}

/** What is worth knowing about a unit before marking it for someone (one person, or nobody in particular). */
function unitHint(unit: TeamUnit, single: { id: string; unitId: string | null } | null, had: string[]): string {
  const others = unit.coordinators.filter(person => person.id !== single?.id).map(person => person.name);
  return [
    single && unit.id === single.unitId ? 'a unidade da pessoa' : null,
    others.length > 0 ? `já coordena: ${inWords(others)}` : !single || !had.includes(unit.id) ? 'sem coordenador' : null,
    !unit.isActive ? 'desativada' : null,
  ].filter(Boolean).join(' · ');
}

/** The units to mark. */
export function UnitChecklist({ units, single, had, chosen, onToggle }: {
  units: TeamUnit[]; single: { id: string; unitId: string | null } | null; had: string[]; chosen: ReadonlySet<string>; onToggle: (id: string) => void;
}) {
  return <div aria-label="Unidades" className="grid max-h-[min(20rem,40vh)] content-start overflow-y-auto rounded-md border border-border p-1" role="group">
    {units.map(unit => <UnitBox checked={chosen.has(unit.id)} hint={unitHint(unit, single, had)} key={unit.id} onToggle={() => onToggle(unit.id)} unit={unit} />)}
  </div>;
}
