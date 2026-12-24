import { CirclePlus } from 'lucide-react';
import type { CompanyRegistry, ParticipantProfile } from '@/api';
import { Input } from '@/components/ui/input';
import UnitTree, { SectorChip, toggleSectorIn, toggleUnitIn } from './UnitTree';

const lower = (text: string) => text.toLocaleLowerCase('pt-BR');

/** The units and sectors to mark: the search (which also makes a missing unit), the tree and the sectors of every unit. */
export default function AudienceUnits({ registry, profiles, units, everywhere, whole, canCreate, disabled, query, creating, onQuery, onCreate, onUnits, onToggleEverywhere }: {
  registry: CompanyRegistry; profiles: readonly ParticipantProfile[]; units: Map<string, Set<string>>; everywhere: ReadonlySet<string>;
  whole: boolean; canCreate: boolean; disabled: boolean; query: string; creating: boolean;
  onQuery: (query: string) => void; onCreate: () => void;
  onUnits: (change: (units: Map<string, Set<string>>) => Map<string, Set<string>>) => void; onToggleEverywhere: (sectorId: string) => void;
}) {
  const inSector = (unitId: string | null, sectorId: string) => profiles.filter(person => person.sectorId === sectorId && (unitId === null || person.unitId === unitId)).length;
  const needle = query.trim().replace(/\s+/g, ' ');
  // a unit or sector put away shows only while the training still names it
  const shownUnits = registry.units.filter(unit => (unit.isActive || units.has(unit.id)) && lower(unit.name).includes(lower(needle)));
  const sectorsOf = (chosen: ReadonlySet<string>) => registry.sectors.filter(sector => sector.isActive || chosen.has(sector.id));
  const offersNew = canCreate && needle.length > 0 && !registry.units.some(unit => lower(unit.name) === lower(needle));

  return (
    <>
      {(canCreate || registry.units.length > 5) && <Input aria-label={canCreate ? 'Buscar ou criar unidade' : 'Buscar unidade'} disabled={disabled} onChange={event => onQuery(event.target.value)}
        onKeyDown={event => { if (event.key === 'Enter') { event.preventDefault(); if (offersNew && shownUnits.length === 0 && !creating) onCreate(); } }}
        placeholder={canCreate ? 'Buscar ou criar unidade' : 'Buscar unidade'} type="search" value={query} />}
      <div className="grid max-h-[42vh] content-start gap-1 overflow-y-auto rounded-md border border-border p-1.5">
        {offersNew && <button className="m-0 flex min-h-10 cursor-pointer items-center gap-2.5 rounded-md border-0 bg-accent px-2 py-2 text-left text-sm font-semibold text-primary hover:bg-accent/70 disabled:cursor-default disabled:opacity-60"
          disabled={creating || disabled} onClick={() => onCreate()} type="button">
          <CirclePlus aria-hidden="true" className="size-4 shrink-0" />
          <span className="min-w-0 truncate">{creating ? 'Criando...' : <>Criar unidade “<span data-no-translate>{needle}</span>”</>}</span>
        </button>}
        {shownUnits.length === 0 && !offersNew && <p className="m-0 p-3 text-sm text-muted-foreground">
          {registry.units.length === 0 ? 'A empresa ainda não tem unidades. Digite o nome de uma para criar.' : 'Nada encontrado.'}
        </p>}
        <UnitTree choice={units} disabled={disabled} onToggleSector={(unitId, sectorId) => onUnits(current => toggleSectorIn(current, unitId, sectorId))}
          onToggleUnit={unitId => onUnits(current => toggleUnitIn(current, unitId))} registry={registry} sectorCount={inSector} units={shownUnits} />
      </div>
      {whole && sectorsOf(everywhere).length > 0 && <div className="grid gap-1.5">
        <p className="m-0 text-[0.8125rem] font-medium" id="audience-everywhere">Em todas as unidades</p>
        <div aria-labelledby="audience-everywhere" className="flex flex-wrap gap-1.5" role="group">
          {sectorsOf(everywhere).map(sector => <SectorChip count={inSector(null, sector.id)} disabled={disabled} key={sector.id} name={sector.name}
            onClick={() => onToggleEverywhere(sector.id)} pressed={everywhere.has(sector.id)} />)}
        </div>
      </div>}
    </>
  );
}
