import type { ImportResult } from '@/api';
import { NativeSelect } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { later } from './collaboratorImport';

// what a sheet would do that deserves a word before confirming

export function UpdateWarning({ counts }: { counts: ImportResult }) {
  return <div className="grid gap-1 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm" role="alert">
    <strong>Atenção: esta planilha altera colaboradores já cadastrados.</strong>
    <span>
      {pluralize(counts.updated, 'colaborador já existe e será atualizado', 'colaboradores já existem e serão atualizados')} com os dados da planilha
      {(counts.passwordsChanged ?? 0) > 0 && <>; {pluralize(counts.passwordsChanged!, 'terá', 'terão')} a senha trocada pela da planilha e {counts.passwordsChanged === 1 ? 'passa' : 'passam'} a entrar só com ela</>}.
      {' '}Confira antes de confirmar.
    </span>
  </div>;
}

export function UnplacedChoice({ unplaced, destination, activeUnits, busy, onChoose }: {
  unplaced: number; destination: string; activeUnits: { id: string; name: string }[]; busy: boolean; onChoose: (destination: string) => void;
}) {
  return <div className="grid gap-1.5 rounded-md border border-warning/40 bg-warning-soft px-3 py-2 text-sm">
    <label className="m-0 flex flex-wrap items-center gap-2" htmlFor="add-destination">
      <strong>{pluralize(unplaced, 'pessoa sem unidade', 'pessoas sem unidade')}:</strong>
      <NativeSelect className="w-auto min-w-48" disabled={busy} id="add-destination" onChange={event => onChoose(event.target.value)} value={destination}>
        <option value="">Escolha o que fazer</option>
        {activeUnits.map(unit => <option key={unit.id} value={unit.id}>Colocar em {unit.name}</option>)}
        <option value={later}>Deixar para depois</option>
      </NativeSelect>
    </label>
    {destination === later && <span className="text-xs text-muted-foreground">Elas não aparecem para nenhum coordenador e só recebem o que é da empresa inteira, até alguém colocá-las em uma unidade.</span>}
  </div>;
}

/** Where the lines that name no unit, or another one, go when a unit is chosen at the top. */
export function ScopeNote({ note, unit, mine }: { note: { filled: number; other: number }; unit: string | null; mine: boolean }) {
  return <p className="m-0 rounded-md bg-accent px-3 py-2 text-sm" role="note">
    {note.filled > 0 && <>{pluralize(note.filled, 'linha sem unidade', 'linhas sem unidade')}: quem ainda não tem uma entra em <strong data-no-translate>{unit}</strong>{mine ? '. ' : ', a escolhida no topo. '}</>}
    {note.other > 0 && <>{pluralize(note.other, 'linha é de outra unidade e fica', 'linhas são de outra unidade e ficam')} na unidade da planilha.</>}
  </p>;
}

/** The units or sectors the sheet names and the company does not have yet. */
export function NewPlaces({ names, one, many }: { names: string[] | null | undefined; one: string; many: (count: number) => string }) {
  if (!names?.length) return null;
  return <p className="m-0 text-sm text-muted-foreground">
    {names.length === 1 ? one : many(names.length)}: <strong className="text-foreground" data-no-translate>{names.join(', ')}</strong>
  </p>;
}
