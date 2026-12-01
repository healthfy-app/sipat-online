import { useState } from 'react';
import { setCoordination, type MovedCoordinator } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { inWords } from './DelegateDialog';

type Choice = 'keep' | 'move' | 'remove';

/**
 * Someone who coordinates a unit now works in another: the coordination does not change by itself, so it is asked. To
 * keep it is the answer that changes nothing.
 */
export default function MovedCoordinatorsDialog({ moved, onDone }: { moved: MovedCoordinator[]; onDone: (message: string) => void | Promise<void> }) {
  const [choices, setChoices] = useState<ReadonlyMap<string, Choice>>(new Map());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const choiceOf = (id: string) => choices.get(id) ?? 'keep';

  async function save() {
    setBusy(true); setError('');
    try {
      const said: string[] = [];
      for (const person of moved) {
        const choice = choiceOf(person.id);
        if (choice === 'keep') continue;
        await setCoordination(person.id, choice === 'move' && person.unitId ? [person.unitId] : []);
        said.push(choice === 'move' ? `${person.name} passou a coordenar ${person.unitName}.` : `${person.name} não coordena mais ${inWords(person.coordinates.map(unit => unit.name))}.`);
      }
      await onDone(said.join(' '));
    } catch (failure) { setError(getErrorMessage(failure)); setBusy(false); }
  }

  return <Dialog busy={busy} description="A pessoa mudou de unidade, e a coordenação não muda sozinha." onClose={() => void onDone('')} title="E a coordenação?">
    <div className="grid gap-4">
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {moved.map(person => {
        const units = inWords(person.coordinates.map(unit => unit.name));
        const option = (value: Choice, label: string) => <label className="m-0 flex min-h-9 cursor-pointer items-center gap-2.5 text-sm">
          <input checked={choiceOf(person.id) === value} className="size-4 shrink-0 accent-[var(--brand-primary)]" name={`moved-${person.id}`} onChange={() => setChoices(current => new Map(current).set(person.id, value))} type="radio" />
          {label}
        </label>;
        return <fieldset className="m-0 grid min-w-0 gap-1 rounded-lg border border-border p-3" key={person.id}>
          <legend className="float-left m-0 mb-1 p-0 text-sm">
            <strong>{person.name}</strong> {person.unitName ? `agora trabalha em ${person.unitName}` : 'ficou sem unidade'} e coordena <strong>{units}</strong>.
          </legend>
          {option('keep', `Manter em ${units}`)}
          {person.unitId && option('move', `Passar a coordenação para ${person.unitName}`)}
          {option('remove', 'Retirar a coordenação')}
        </fieldset>;
      })}
      <DialogActions>
        <Button data-autofocus disabled={busy} onClick={() => void save()}>{busy ? 'Salvando...' : 'Concluir'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
