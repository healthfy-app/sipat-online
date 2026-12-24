import { useEffect, useEffectEvent, useState, type FormEvent } from 'react';
import { delegateCoordination, getCompanyTeam, setCoordination, type CompanyTeam } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote, WarningNote } from '@/components/ui/note';
import { PeoplePicker, readPickable, type PickablePerson } from './PeoplePicker';
import { getErrorMessage } from '@/lib/errorMessage';
import { afterwards, inWords, toggled, type DelegatePerson, type Outcome } from './delegation';
import { UnitsOfPeople } from './UnitsOfPeople';
import { WhatItGives } from './WhatItGives';

export { inWords, type DelegatePerson };

/** Who coordinates one unit: the people of it come first. */
function PeopleOfUnit({ unit, team, people, onClose, onDone }: Outcome & { unit: { id: string; name: string }; team: CompanyTeam; people: PickablePerson[] }) {
  const now = team.units.find(item => item.id === unit.id)?.coordinators ?? [];
  const [chosen, setChosen] = useState<ReadonlySet<string>>(() => new Set(now.map(person => person.id)));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const added = [...chosen].filter(id => !now.some(person => person.id === id));
  const removed = now.filter(person => !chosen.has(person.id));

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      if (added.length > 0) await delegateCoordination({ userIds: added, unitIds: [unit.id] });
      for (const person of removed)
        await setCoordination(person.id, team.units.filter(item => item.id !== unit.id && item.coordinators.some(other => other.id === person.id)).map(item => item.id));
      const names = [...now.filter(person => chosen.has(person.id)).map(person => person.name), ...added.map(id => people.find(person => person.id === id)?.name ?? '')];
      await onDone(names.length === 0 ? `${unit.name} ficou sem coordenador.` : `${inWords(names)} ${names.length === 1 ? 'coordena' : 'coordenam'} ${unit.name}. ${added.length > 0 ? afterwards : ''}`.trim());
    } catch (failure) { setError(getErrorMessage(failure)); setBusy(false); }
  }

  return <Dialog busy={busy} description={`Quem coordena ${unit.name}.`} onClose={onClose} title={now.length > 0 ? 'Mudar coordenação' : 'Delegar coordenação'}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      <ErrorNote>{error}</ErrorNote>
      <PeoplePicker first={person => now.some(item => item.id === person.id) || person.unitId === unit.id} label={`Quem coordena ${unit.name}`} onToggle={id => setChosen(current => toggled(current, id))} people={people} selected={chosen} />
      {removed.length > 0
        ? <WarningNote className="font-normal" role="note"><span data-no-translate>{inWords(removed.map(person => person.name))}</span> {removed.length === 1 ? 'deixa' : 'deixam'} de ver <span data-no-translate>{unit.name}</span> agora. O que {removed.length === 1 ? 'montou' : 'montaram'} continua da unidade.</WarningNote>
        : <WhatItGives />}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || (added.length === 0 && removed.length === 0)} type="submit">{busy ? 'Salvando...' : now.length > 0 ? 'Salvar' : 'Delegar coordenação'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

/**
 * Gives, changes and takes the coordination of units. It opens the same way from three places: about people (chosen in
 * the list of collaborators), about a unit (where its coordinators are named), or about nobody yet, and then it starts by
 * asking who.
 */
export default function DelegateDialog({ people, unit = null, onClose, onDone }: Outcome & { people?: DelegatePerson[]; unit?: { id: string; name: string } | null }) {
  const [team, setTeam] = useState<CompanyTeam | null>(null);
  const [everyone, setEveryone] = useState<PickablePerson[] | null>(null);
  const [error, setError] = useState('');
  const [picked, setPicked] = useState<ReadonlySet<string>>(new Set());
  const [asking, setAsking] = useState(!people);

  // the dialog is about who it opened for: it does not change while it is open
  const readList = useEffectEvent(() => (people ? Promise.resolve(null) : readPickable()));
  useEffect(() => {
    let current = true;
    Promise.all([getCompanyTeam(), readList()]).then(
      ([loaded, list]) => { if (current) { setTeam(loaded); setEveryone(list); } },
      (failure: unknown) => { if (current) setError(getErrorMessage(failure)); });
    return () => { current = false; };
  }, []);

  if (!team || (!people && !everyone)) {
    return <Dialog onClose={onClose} title="Delegar coordenação">
      {error ? <ErrorNote>{error}</ErrorNote> : <p className="m-0 text-sm text-muted-foreground" role="status">Carregando...</p>}
    </Dialog>;
  }
  if (unit && everyone) return <PeopleOfUnit onClose={onClose} onDone={onDone} people={everyone} team={team} unit={unit} />;
  if (!asking || people) {
    const chosen = people ?? everyone!.filter(person => picked.has(person.id));
    return <UnitsOfPeople onBack={people ? undefined : () => setAsking(true)} onClose={onClose} onDone={onDone} onTeam={setTeam} people={chosen} team={team} />;
  }
  return <Dialog description="Quem vai cuidar de uma unidade." onClose={onClose} title="Delegar coordenação">
    <div className="grid gap-4">
      <PeoplePicker label="Quem vai coordenar" onToggle={id => setPicked(current => toggled(current, id))} people={everyone!} selected={picked} />
      <DialogActions>
        <Button onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={picked.size === 0} onClick={() => setAsking(false)}>Continuar</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
