import type { ImportResult } from '@/api';
import type { useUnitScope } from '@/trainings/audience/unitScope';
import { columnLabels, type Preview } from './collaboratorImport';
import { NewPlaces, ScopeNote, UnplacedChoice, UpdateWarning } from './SheetNotices';
import type { useSheetImport } from './useSheetImport';

/** What confirming the sheet will do, before anything is written. */
export default function SheetPreview({ preview, rejected, sheet: { destination, choose, scopeNote, scopeUnit }, activeUnits, unitScope, mustChoose, busy }: {
  preview: Preview; rejected: ImportResult['rejected']; sheet: ReturnType<typeof useSheetImport>;
  activeUnits: { id: string; name: string }[]; unitScope: ReturnType<typeof useUnitScope>; mustChoose: boolean; busy: boolean;
}) {
  const counts = preview.result;
  return <div aria-live="polite" className="grid gap-2">
    {/* a column the sheet has but we did not recognize (a header saved in another encoding, a new name) shows by its absence */}
    <p className="m-0 text-xs text-muted-foreground">Colunas reconhecidas: {preview.columns.map(column => columnLabels[column]).join(', ')}</p>
    <p className="m-0 text-sm">
      <strong>{counts.created}</strong> serão criados · <strong>{counts.updated}</strong> atualizados · <strong>{counts.unchanged}</strong> sem mudança · <strong>{rejected.length}</strong> recusados
    </p>
    {/* a sheet of people who already exist is an update: it changes their data, and their password, on confirming */}
    {counts.updated > 0 && <UpdateWarning counts={counts} />}
    {preview.unplaced > 0 && !unitScope.unitId && !mustChoose && <UnplacedChoice activeUnits={activeUnits} busy={busy} destination={destination} onChoose={value => void choose(value)} unplaced={preview.unplaced} />}
    {scopeNote && scopeNote.filled + scopeNote.other > 0 && <ScopeNote mine={unitScope.mine} note={scopeNote} unit={scopeUnit} />}
    <NewPlaces one="Unidade nova, será criada" many={count => `${count} unidades novas serão criadas`} names={counts.newUnits} />
    <NewPlaces one="Setor novo, será criado" many={count => `${count} setores novos serão criados`} names={counts.newSectors} />
    {rejected.length > 0 && <ul className="m-0 grid max-h-32 list-none gap-0.5 overflow-auto p-0 text-xs text-warning">
      {rejected.slice(0, 8).map(item => <li key={item.row}>Linha {item.row}{item.login ? ` · ${item.login}` : ''}: {item.message}</li>)}
      {rejected.length > 8 && <li>{`e mais ${rejected.length - 8}`}</li>}
    </ul>}
  </div>;
}
