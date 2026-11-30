import { Check, Search } from 'lucide-react';
import { useId, useState } from 'react';
import type { SignupOpening, SignupPlace } from '@/api';
import { cn } from '@/lib/utils';
import { failure, field, label } from './look';

/** From this many on, the list brings a field to search it. */
const searchFrom = 9;
const plain = (text: string) => text.normalize('NFD').replace(/\p{Mn}/gu, '').toLowerCase();

function Mark({ on }: { on: boolean }) {
  return <span aria-hidden="true" className={cn('grid size-6 shrink-0 place-items-center rounded-full border-2 transition-colors', on ? 'border-(--company) bg-(--company) text-white' : 'border-[#b7c9be]')}>
    {on && <Check className="size-4" strokeWidth={3.5} />}
  </span>;
}

const row = 'relative flex min-h-14 items-center gap-3 rounded-2xl border px-4 py-3 text-[1.0625rem] leading-snug font-semibold transition-colors';

/** The places as big rows to tap, one of them marked: nothing to open, nothing hidden in a menu. */
function Places({ title, noun, places, value, onChange, error }: {
  title: string; noun: string; places: SignupPlace[]; value: string | null; onChange: (id: string) => void; error: string | null;
}) {
  const id = useId();
  const [query, setQuery] = useState('');
  const shown = places.filter(place => plain(place.name).includes(plain(query.trim())) || place.id === value);
  return (
    <fieldset aria-describedby={error ? `${id}-error` : undefined} className="m-0 grid min-w-0 gap-2.5 border-0 p-0">
      <legend className={cn(label, 'mb-2.5 p-0')}>{title}</legend>
      {places.length >= searchFrom && <label className="relative block">
        <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-4 size-5 -translate-y-1/2 text-[#52635b]" />
        <input aria-label={`Buscar ${noun}`} autoComplete="off" className={cn(field, 'pl-12')} onChange={event => setQuery(event.target.value)} placeholder={`Buscar ${noun}`} type="search" value={query} />
      </label>}
      <div className="grid gap-2">
        {shown.map(place => {
          const chosen = place.id === value;
          return <label className={cn(row, 'cursor-pointer has-focus-visible:outline-3 has-focus-visible:outline-offset-2 has-focus-visible:outline-(--company)',
            chosen ? 'border-(--company) bg-(--company-soft) text-(--company-ink)' : 'border-[#b7c9be] bg-white text-[#0e2a22] hover:border-(--company)')} key={place.id}>
            <input checked={chosen} className="sr-only" name={id} onChange={() => onChange(place.id)} type="radio" value={place.id} />
            <span className="min-w-0 flex-1 wrap-anywhere">{place.name}</span>
            <Mark on={chosen} />
          </label>;
        })}
        {shown.length === 0 && <p className="m-0 px-1 py-3 text-base text-[#52635b]">Nada encontrado com esse nome.</p>}
      </div>
      {error && <p className={failure} id={`${id}-error`} role="alert">{error}</p>}
    </fieldset>
  );
}

/**
 * Where the person works: the unit, and then the sectors that unit has. What the link already says is not asked. Once
 * chosen, the unit folds into one line, and the sectors come where the eyes are.
 */
export function PlaceStep({ opening, unitId, sectorId, onChange, errors }: {
  opening: SignupOpening; unitId: string | null; sectorId: string | null;
  onChange: (place: { unitId: string | null; sectorId: string | null }) => void;
  errors: { unit?: string; sector?: string };
}) {
  const unit = opening.units.find(item => item.id === (opening.unit?.id ?? unitId));
  const asksSector = !opening.sector && (unit?.sectors.length ?? 0) > 0;
  const folded = !opening.unit && asksSector && opening.units.length > 1;
  return (
    <div className="grid gap-6">
      {!opening.unit && (folded && unit
        ? <div className="grid gap-2.5">
          <p className={label}>Sua unidade</p>
          <div className={cn(row, 'border-(--company) bg-(--company-soft) py-1.5 pr-2 text-(--company-ink)')}>
            <Mark on /><span className="min-w-0 flex-1 wrap-anywhere">{unit.name}</span>
            <button aria-label={`Trocar a unidade ${unit.name}`} className="m-0 min-h-11 shrink-0 cursor-pointer rounded-xl border-0 bg-transparent px-3 text-base font-bold text-(--company) underline-offset-4 hover:underline focus-visible:outline-3 focus-visible:outline-(--company)"
              onClick={() => onChange({ unitId: null, sectorId: null })} type="button">Trocar</button>
          </div>
        </div>
        : <Places error={errors.unit ?? null} noun="unidade" onChange={id => onChange({ unitId: id, sectorId: null })} places={opening.units} title="Sua unidade" value={unitId} />)}
      {asksSector && unit && <div className="motion-safe:animate-arrive" key={unit.id}>
        <Places error={errors.sector ?? null} noun="setor" onChange={id => onChange({ unitId: unit.id, sectorId: id })} places={unit.sectors} title="Seu setor" value={sectorId} />
      </div>}
    </div>
  );
}
