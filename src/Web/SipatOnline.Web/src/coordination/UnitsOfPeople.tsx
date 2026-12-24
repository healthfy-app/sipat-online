import { useState, type FormEvent } from 'react';
import { addRegistryItems, getCompanyTeam, type CompanyTeam } from '@/api';
import { LeftOutList } from '@/collaborators/LeftOutList';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote, WarningNote } from '@/components/ui/note';
import { pluralize } from '@/courseEditor/courseFormat';
import { getErrorMessage } from '@/lib/errorMessage';
import { useSending } from '@/lib/useSending';
import { inWords, toggled, type DelegatePerson, type Outcome } from './delegation';
import { EachOrAllUnits } from './EachOrAllUnits';
import { FirstUnit } from './FirstUnit';
import { changeOfUnits, giveUnits, unitsAtStake, type Delegated } from './giveUnits';
import { UnitChecklist } from './UnitChecklist';
import { WhatItGives } from './WhatItGives';

/** Who was left out of what was asked for many, in a dialog of its own: it opens in the place of the choosing one. */
function KeptDialog({ kept, onClose }: { kept: Delegated['kept']; onClose: () => void }) {
  return <Dialog description="Os outros já coordenam. Estes ficaram de fora:" onClose={onClose} title="Nem todos receberam a coordenação">
    <LeftOutList onClose={onClose} people={kept} />
  </Dialog>;
}

/** Which units the people chosen coordinate: one person's, exactly; many, each their own or all the same. */
export function UnitsOfPeople({ people, team, onTeam, onBack, onClose, onDone }: Outcome & {
  people: DelegatePerson[]; team: CompanyTeam; onTeam: (team: CompanyTeam) => void; onBack?: () => void;
}) {
  const { single, had, units, isOffered, nameOf } = unitsAtStake(team, people);
  // the unit of the person comes marked; whoever already coordinates opens on what they have
  const [chosen, setChosen] = useState<ReadonlySet<string>>(() => new Set(had.length > 0 ? had : single && isOffered(single.unitId) ? [single.unitId!] : []));
  const [own, setOwn] = useState(!single);
  const { busy, error, setError, send } = useSending();
  const [kept, setKept] = useState<Delegated | null>(null);

  const { left, changed, removing } = changeOfUnits({ single, had, chosen, own, people, isOffered });

  async function create(name: string) {
    setError('');
    try {
      await addRegistryItems('units', [name]);
      const next = await getCompanyTeam();
      onTeam(next);
      const made = next.units.find(unit => unit.name.toLocaleLowerCase('pt-BR') === name.toLocaleLowerCase('pt-BR'));
      if (made) { setChosen(new Set([made.id])); setOwn(false); }
    } catch (failure) { setError(getErrorMessage(failure)); }
  }

  function save(event: FormEvent) {
    event.preventDefault();
    void send(async () => {
      const outcome = await giveUnits({ single, people, own, chosen: [...chosen], nameOf });
      if (outcome.kept.length === 0) await onDone(outcome.message);
      else setKept(outcome);
    });
  }

  if (kept) return <KeptDialog kept={kept.kept} onClose={() => void onDone(kept.message)} />;

  const boxes = <UnitChecklist chosen={chosen} had={had} onToggle={id => setChosen(current => toggled(current, id))} single={single} units={units} />;

  return <Dialog busy={busy} onClose={onClose} title={had.length > 0 ? 'Mudar coordenação' : 'Delegar coordenação'}
    description={single ? <><span data-no-translate>{single.name}</span> · {nameOf(single.unitId) ? `trabalha em ${nameOf(single.unitId)}` : 'sem unidade'}</> : pluralize(people.length, 'colaborador', 'colaboradores')}>
    <form className="grid gap-4" onSubmit={save}>
      <ErrorNote>{error}</ErrorNote>
      {units.length === 0 && <FirstUnit onCreated={create} />}
      {units.length > 0 && single && <div className="grid gap-2">
        <p className="m-0 text-sm font-semibold">Quais unidades esta pessoa vai coordenar?</p>
        {boxes}
      </div>}
      {units.length > 0 && !single && <EachOrAllUnits onOwn={setOwn} own={own} without={people.filter(person => !isOffered(person.unitId))}>{boxes}</EachOrAllUnits>}
      {left.length > 0
        ? <WarningNote className="font-normal" role="note">A pessoa deixa de ver <span data-no-translate>{inWords(left.map(id => nameOf(id) ?? ''))}</span> agora. O que ela montou continua da unidade.</WarningNote>
        : <WhatItGives />}
      <DialogActions>
        {onBack && <Button disabled={busy} onClick={onBack} type="button" variant="ghost">Voltar</Button>}
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !changed} type="submit" variant={removing ? 'danger' : undefined}>{busy ? 'Salvando...' : removing ? 'Retirar coordenação' : had.length > 0 ? 'Salvar' : 'Delegar coordenação'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
