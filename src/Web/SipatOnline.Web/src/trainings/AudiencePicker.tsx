import { useState } from 'react';
import { addRegistryItems, type AudienceTarget, type CompanyRegistry, type ParticipantProfile } from '@/api';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { cn } from '@/lib/utils';
import AudienceCount from './AudienceCount';
import AudienceUnits from './AudienceUnits';
import { useAudienceChoice } from './useAudienceChoice';

const lower = (text: string) => text.toLocaleLowerCase('pt-BR');
const noProfiles: readonly ParticipantProfile[] = [];

/**
 * Who a training is for, to be chosen: the whole company, or some units, each all of it unless narrowed to some of its
 * sectors (the HR of Minas, the IT of São Paulo); a sector can also be marked for every unit. A unit that is missing is
 * made right here. Nothing is marked until someone marks it: `onChange` gets null while it is not said, so a training
 * never goes to everyone by accident. Who coordinates units chooses only among them.
 */
export default function AudiencePicker({ value, registry, profiles = noProfiles, disabled = false, whole = true, canCreate = true, onChange, onRegistryChanged, onBusy }: {
  /** What it starts on; null: nothing said yet. */
  value: AudienceTarget[] | null;
  registry: CompanyRegistry;
  /** Where each person is, to say how many of a unit are in each sector. */
  profiles?: readonly ParticipantProfile[];
  disabled?: boolean;
  /** False for who reaches only some units: there is no whole company, nor a sector in every unit, to choose. */
  whole?: boolean;
  canCreate?: boolean;
  onChange: (targets: AudienceTarget[] | null) => void;
  onRegistryChanged?: (registry: CompanyRegistry) => void;
  onBusy?: (busy: boolean) => void;
}) {
  const { mode, setMode, choosing, units, setUnits, everywhere, setEverywhere, said, count } = useAudienceChoice({ value, registry, whole, onChange });
  const [query, setQuery] = useState('');
  const { busy: creating, error, send } = useSending();

  const toggleEverywhere = (sectorId: string) => setEverywhere(current => { const next = new Set(current); if (!next.delete(sectorId)) next.add(sectorId); return next; });

  function createUnit() {
    const name = query.trim().replace(/\s+/g, ' ');
    onBusy?.(true);
    void send(async () => {
      try {
        const next = await addRegistryItems('units', [name]);
        onRegistryChanged?.(next);
        const made = next.units.find(unit => lower(unit.name) === lower(name));
        if (made) setUnits(current => new Map(current).set(made.id, new Set()));
        setQuery('');
      } finally { onBusy?.(false); }
    });
  }

  const option = (value: 'company' | 'choose', label: string, hint: string) => <label className={cn('m-0 flex flex-1 cursor-pointer items-start gap-2.5 rounded-lg border px-3 py-2.5 text-sm transition-colors',
    mode === value ? 'border-primary bg-accent' : 'border-border hover:bg-muted')}>
    <input aria-label={label} checked={mode === value} className="mt-0.5 size-4 shrink-0 accent-primary" disabled={disabled} name="audience-mode" onChange={() => setMode(value)} type="radio" />
    <span className="grid gap-0.5"><strong className="font-semibold">{label}</strong><span className="text-xs text-muted-foreground">{hint}</span></span>
  </label>;

  return <div className="grid gap-4">
    <ErrorNote>{error}</ErrorNote>
    {whole && <div className="flex gap-2 max-[640px]:flex-col" role="radiogroup" aria-label="Para quem">
      {option('company', 'Empresa inteira', 'Todos os colaboradores, de qualquer unidade.')}
      {option('choose', 'Escolher unidades e setores', 'Só quem é das unidades e dos setores marcados.')}
    </div>}

    {choosing && <AudienceUnits canCreate={canCreate} creating={creating} disabled={disabled} everywhere={everywhere} onCreate={createUnit} onQuery={setQuery}
      onToggleEverywhere={toggleEverywhere} onUnits={setUnits} profiles={profiles} query={query} registry={registry} units={units} whole={whole} />}

    <AudienceCount count={count} mode={mode} said={said} />
  </div>;
}
