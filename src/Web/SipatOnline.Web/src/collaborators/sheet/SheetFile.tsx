import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import type { useSheetImport } from './useSheetImport';

/** The file, and before it where its people without a unit go, for who has to say it first. */
export function SheetFile({ sheet: { destination, choose, chooseFile }, activeUnits, mustChoose, busy }: {
  sheet: ReturnType<typeof useSheetImport>; activeUnits: { id: string; name: string }[]; mustChoose: boolean; busy: boolean;
}) {
  return <>
    {mustChoose && <Field htmlFor="add-destination" label="Quem não tem unidade na planilha entra em">
      <NativeSelect disabled={busy} id="add-destination" onChange={event => void choose(event.target.value)} value={destination}>
        <option value="">Escolha a unidade</option>
        {activeUnits.map(unit => <option data-no-translate key={unit.id} value={unit.id}>{unit.name}</option>)}
      </NativeSelect>
    </Field>}
    <Field hint="Quem já está cadastrado é atualizado com a planilha, inclusive a senha. Célula vazia não apaga o que já está cadastrado." htmlFor="add-sheet" label="Planilha">
      <input accept=".csv,.xlsx" disabled={busy || (mustChoose && destination === '')} id="add-sheet" onChange={event => void chooseFile(event)} type="file" />
    </Field>
  </>;
}
