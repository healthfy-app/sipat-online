import type { ImportResult } from '@/api';
import { NativeSelect } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import type { useUnitScope } from '@/trainings/unitScope';
import { columnLabels, later, type Preview } from './collaboratorImport';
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
    {counts.updated > 0 && <div className="grid gap-1 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm" role="alert">
      <strong>Atenção: esta planilha altera colaboradores já cadastrados.</strong>
      <span>
        {pluralize(counts.updated, 'colaborador já existe e será atualizado', 'colaboradores já existem e serão atualizados')} com os dados da planilha
        {(counts.passwordsChanged ?? 0) > 0 && <>; {pluralize(counts.passwordsChanged!, 'terá', 'terão')} a senha trocada pela da planilha e {counts.passwordsChanged === 1 ? 'passa' : 'passam'} a entrar só com ela</>}.
        {' '}Confira antes de confirmar.
      </span>
    </div>}
    {preview.unplaced > 0 && !unitScope.unitId && !mustChoose && <div className="grid gap-1.5 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm">
      <label className="m-0 flex flex-wrap items-center gap-2" htmlFor="add-destination">
        <strong>{pluralize(preview.unplaced, 'pessoa sem unidade', 'pessoas sem unidade')}:</strong>
        <NativeSelect className="w-auto min-w-48" disabled={busy} id="add-destination" onChange={event => void choose(event.target.value)} value={destination}>
          <option value="">Escolha o que fazer</option>
          {activeUnits.map(unit => <option key={unit.id} value={unit.id}>Colocar em {unit.name}</option>)}
          <option value={later}>Deixar para depois</option>
        </NativeSelect>
      </label>
      {destination === later && <span className="text-xs text-muted-foreground">Elas não aparecem para nenhum coordenador e só recebem o que é da empresa inteira, até alguém colocá-las em uma unidade.</span>}
    </div>}
    {scopeNote && scopeNote.filled + scopeNote.other > 0 && <p className="m-0 rounded-md bg-accent px-3 py-2 text-sm" role="note">
      {scopeNote.filled > 0 && <>{pluralize(scopeNote.filled, 'linha sem unidade', 'linhas sem unidade')}: quem ainda não tem uma entra em <strong data-no-translate>{scopeUnit}</strong>{unitScope.mine ? '. ' : ', a escolhida no topo. '}</>}
      {scopeNote.other > 0 && <>{pluralize(scopeNote.other, 'linha é de outra unidade e fica', 'linhas são de outra unidade e ficam')} na unidade da planilha.</>}
    </p>}
    {(counts.newUnits?.length ?? 0) > 0 && <p className="m-0 text-sm text-muted-foreground">
      {counts.newUnits!.length === 1 ? 'Unidade nova, será criada' : `${counts.newUnits!.length} unidades novas serão criadas`}: <strong className="text-foreground" data-no-translate>{counts.newUnits!.join(', ')}</strong>
    </p>}
    {(counts.newSectors?.length ?? 0) > 0 && <p className="m-0 text-sm text-muted-foreground">
      {counts.newSectors!.length === 1 ? 'Setor novo, será criado' : `${counts.newSectors!.length} setores novos serão criados`}: <strong className="text-foreground" data-no-translate>{counts.newSectors!.join(', ')}</strong>
    </p>}
    {rejected.length > 0 && <ul className="m-0 grid max-h-32 list-none gap-0.5 overflow-auto p-0 text-xs text-warning">
      {rejected.slice(0, 8).map(item => <li key={item.row}>Linha {item.row}{item.login ? ` · ${item.login}` : ''}: {item.message}</li>)}
      {rejected.length > 8 && <li>{`e mais ${rejected.length - 8}`}</li>}
    </ul>}
  </div>;
}
