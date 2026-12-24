import { Building2, Network } from 'lucide-react';
import { useRef, useState } from 'react';
import {
  addRegistryItems, addUnitSectors, changePlacement, removeRegistryItem, removeUnitSector,
  type CompanyRegistry, type MovedCoordinator, type ParticipantProfile,
} from '@/api';
import { Button } from '@/components/ui/button';
import { ChoiceList } from '@/components/ui/choice-list';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { pluralize } from '@/courseEditor/courseFormat';
import { useUnitScope } from '@/trainings/audience/unitScope';
import { companyRegistry } from '@/collaborators/companyPeople';
import { none, placementChoices, sentence, words, type Picked, type Tab } from './placementChoices';
import { PlacementTab } from './PlacementTab';
import { getErrorMessage } from '@/lib/errorMessage';

const same = (a: string, b: string) => a.toLocaleLowerCase('pt-BR') === b.toLocaleLowerCase('pt-BR');

/**
 * Puts the chosen people in a unit and in a sector, picked the way the videos' assuntos are: search, pick, make the
 * one that is missing, take off the one not wanted. A person has one unit and one sector, so each list is a choice of
 * one. Only the list that was touched changes anyone; the trainings follow the people (the server says what they got).
 * Who looks after only some units moves people between those: the units of the company are not theirs to make or to leave.
 */
export default function PlacementDialog({ people, profiles, registry: givenRegistry, onClose, onSaved, onRegistryChanged }: {
  people: string[]; profiles: ReadonlyMap<string, ParticipantProfile>; registry: CompanyRegistry;
  onClose: () => void;
  /** `moved`: the ones who changed unit and coordinate another, which is asked about next. */
  onSaved: (message: string, moved: MovedCoordinator[]) => void | Promise<void>;
  onRegistryChanged?: (registry: CompanyRegistry) => void;
}) {
  const { mine } = useUnitScope();
  const [registry, setRegistry] = useState(givenRegistry);
  const [tab, setTab] = useState<Tab>('unit');
  const [picked, setPicked] = useState<Picked>({});
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const done = useRef<{ parts: string[]; moved: MovedCoordinator[]; sent: Picked }>({ parts: [], moved: [], sent: {} });

  const text = words[tab];
  const { sectorUnit, inUnit, items, choices, marks } = placementChoices({ registry, profiles, people, picked, tab, mine });

  function accept(next: CompanyRegistry) { setRegistry(next); onRegistryChanged?.(next); }

  async function create(name: string) {
    setError('');
    try {
      const next = inUnit && sectorUnit ? await addUnitSectors(sectorUnit.id, [name]) : await addRegistryItems(text.kind, [name]);
      accept(next);
      const made = next[text.kind].find(item => same(item.name, name));
      if (made) setPicked(current => ({ ...current, [tab]: made.id }));
    } catch (failure) { setError(getErrorMessage(failure)); throw failure; }
  }

  async function remove(id: string) {
    setError('');
    try {
      // inside a unit, a sector only leaves that unit; in the whole list, it is put away or deleted
      if (inUnit && sectorUnit) accept(await removeUnitSector(sectorUnit.id, id));
      else { await removeRegistryItem(text.kind, id); accept(await companyRegistry()); }
      setPicked(current => current[tab] === id ? { ...current, [tab]: undefined } : current);
    } catch (failure) { setError(getErrorMessage(failure)); throw failure; }
  }

  async function save() {
    setBusy(true); setError('');
    try {
      const { parts, moved, sent } = done.current;
      for (const field of ['unit', 'sector'] as const) {
        const value = picked[field];
        // what already went through on a try the other half stopped is not sent again
        if (value === undefined || sent[field] === value) continue;
        const result = await changePlacement(people, field, value === none ? null : value);
        moved.push(...(result.coordinators ?? []));
        sent[field] = value;
        if (result.changed === 0) continue;
        parts.push(sentence(result, field, value === none ? null : registry[words[field].kind].find(item => item.id === value)?.name ?? ''));
      }
      await finish();
    } catch (failure) { setError(getErrorMessage(failure)); setBusy(false); }
  }

  const finish = () => {
    const { parts, moved } = done.current;
    return onSaved(parts.length > 0 ? parts.join(' ') : 'Nada mudou: as pessoas já estavam ali.', moved);
  };
  // closed after half of it went through: the list is read again and the coordinators who moved are still asked about
  const close = () => { if (Object.keys(done.current.sent).length > 0) { void finish(); onClose(); } else onClose(); };

  return <Dialog busy={busy} description={`Vale para ${pluralize(people.length, 'colaborador escolhido', 'colaboradores escolhidos')}. Só muda o que você marcar.`} onClose={close} title="Unidade e setor">
    <div className="grid gap-3">
      <ErrorNote>{error}</ErrorNote>
      <div className="flex gap-1 rounded-lg bg-muted p-1" role="tablist">
        <PlacementTab changed={picked.unit !== undefined} Icon={Building2} label={words.unit.tab} onSelect={() => setTab('unit')} selected={tab === 'unit'} />
        <PlacementTab changed={picked.sector !== undefined} Icon={Network} label={words.sector.tab} onSelect={() => setTab('sector')} selected={tab === 'sector'} />
      </div>
      <p className="m-0 text-[0.8125rem] text-muted-foreground">{tab === 'sector' ? (inUnit && sectorUnit ? `Setores de ${sectorUnit.name}.` : 'O setor das pessoas. Com uma unidade escolhida, aparecem só os setores dela.') : text.hint}</p>
      <ChoiceList canRemove={choice => choice.id !== none} choices={choices} disabled={busy} key={tab} marks={marks} mode="single" noun={text.noun}
        onCreate={mine && !inUnit ? undefined : create} onRemove={mine && !inUnit ? undefined : remove} onToggle={id => setPicked(current => ({ ...current, [tab]: id }))}
        removeNote={choice => {
          const count = items.find(item => item.id === choice.id)?.peopleCount ?? 0;
          if (inUnit && sectorUnit) return count === 0 ? `Sai de ${sectorUnit.name}; continua na lista da empresa.` : `${pluralize(count, 'pessoa', 'pessoas')} de ${sectorUnit.name} ${count === 1 ? 'está' : 'estão'} nele: mude o setor antes.`;
          return count === 0 ? text.empty : text.stay(count);
        }}
        removeVerb="Tirar" someLabel="(em parte das pessoas)" />
      <DialogActions>
        <Button disabled={busy} onClick={close} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || (picked.unit === undefined && picked.sector === undefined)} onClick={() => void save()} type="button">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </div>
  </Dialog>;
}
