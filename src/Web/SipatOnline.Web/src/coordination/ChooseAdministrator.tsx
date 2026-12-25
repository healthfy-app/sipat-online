import { useEffect, useState } from 'react';
import type { AccountTarget } from '@/collaborators/dialogs/accountDialog';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { getErrorMessage } from '@/lib/errorMessage';
import { PeoplePicker, readPickable, type PickablePerson } from './PeoplePicker';

/** The operation chooses, among the collaborators, who starts administrating the company. */
export function ChooseAdministrator({ onClose, onChosen }: { onClose: () => void; onChosen: (person: AccountTarget) => void }) {
  const [people, setPeople] = useState<PickablePerson[] | null>(null);
  const [picked, setPicked] = useState<string | null>(null);
  const [error, setError] = useState('');
  useEffect(() => { readPickable().then(setPeople, (failure: unknown) => setError(getErrorMessage(failure))); }, []);
  const chosen = people?.find(person => person.id === picked);
  return <Dialog description="Quem passa a administrar a empresa, com a conta que já tem." onClose={onClose} title="Escolher um colaborador">
    <div className="grid gap-4">
      <ErrorNote>{error}</ErrorNote>
      {!people && !error && <p className="m-0 text-sm text-muted-foreground" role="status">Carregando...</p>}
      {people && <PeoplePicker label="Colaboradores" onToggle={setPicked} people={people} selected={new Set(picked ? [picked] : [])} single />}
      <DialogActions>
        <Button onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={!chosen} onClick={() => chosen && onChosen({ id: chosen.id, displayName: chosen.name })}>Continuar</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
