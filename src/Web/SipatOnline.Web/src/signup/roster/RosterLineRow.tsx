import { X } from 'lucide-react';
import type { KeyboardEvent } from 'react';
import type { CompanyRegistry, RegistryItem } from '@/api';
import { sectorsOfUnit } from '@/collaborators/dialogs/unitSectors';
import { Button } from '@/components/ui/button';
import { Input, NativeSelect } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { cn } from '@/lib/utils';
import { isBlank, type Line } from './rosterLines';

/** One person of the HR list being typed in, with what the server had against them. */
export function RosterLineRow({ line, index, units, registry, columns, busy, onChange, onRemove, onNext }: {
  line: Line; index: number; units: RegistryItem[]; registry: CompanyRegistry | null; columns: string; busy: boolean;
  onChange: (part: Partial<Line>) => void; onRemove: () => void;
  /** "Enter" on the name: on to the next person. */
  onNext: () => void;
}) {
  const unit = units.find(item => item.name === line.unit);
  const sectors = sectorsOfUnit(registry, unit?.id ?? null);
  const place = `pessoa ${index + 1}`;
  return <li className="grid gap-1 motion-safe:animate-arrive">
    <div className={cn('grid items-center gap-2 max-sm:grid-cols-2 max-sm:rounded-lg max-sm:bg-muted/60 max-sm:p-3', columns)}>
      <Input aria-invalid={line.error ? true : undefined} aria-label={`Login (matrícula) da ${place}`} autoComplete="off" className="tabular-nums max-sm:col-span-2" data-autofocus={index === 0 ? true : undefined} data-first
        maxLength={limits.registration} onChange={event => onChange({ registration: event.target.value })} placeholder="Login (matrícula)" spellCheck={false} value={line.registration} />
      <Input aria-invalid={line.error ? true : undefined} aria-label={`Nome completo da ${place}`} autoComplete="off" className="max-sm:col-span-2" maxLength={limits.personName} onChange={event => onChange({ name: event.target.value })}
        onKeyDown={(event: KeyboardEvent) => { if (event.key === 'Enter') { event.preventDefault(); onNext(); } }} placeholder="Nome completo" spellCheck={false} value={line.name} />
      {units.length > 0 && <>
        <NativeSelect aria-label={`Unidade da ${place}`} onChange={event => onChange({ unit: event.target.value, sector: '' })} value={line.unit}>
          <option value="">Unidade</option>
          {line.unit && !unit && <option value={line.unit}>{line.unit} (não cadastrada)</option>}
          {units.map(item => <option data-no-translate key={item.id} value={item.name}>{item.name}</option>)}
        </NativeSelect>
        <NativeSelect aria-label={`Setor da ${place}`} disabled={sectors.length === 0 && !line.sector} onChange={event => onChange({ sector: event.target.value })} value={line.sector}>
          <option value="">Setor</option>
          {line.sector && !sectors.some(item => item.name === line.sector) && <option data-no-translate value={line.sector}>{line.sector}</option>}
          {sectors.map(item => <option data-no-translate key={item.id} value={item.name}>{item.name}</option>)}
        </NativeSelect>
      </>}
      <Button aria-label={`Tirar a ${place}`} className={cn('rounded-full max-sm:col-span-2 max-sm:justify-self-end', isBlank(line) && 'invisible max-sm:hidden')} disabled={busy} onClick={onRemove} size="icon-sm" variant="ghost"><X aria-hidden="true" /></Button>
    </div>
    {line.error && <p className="m-0 px-1 text-[0.8125rem] leading-snug font-medium text-destructive" role="alert">{line.error}</p>}
  </li>;
}
