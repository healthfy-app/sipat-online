import { Check, X } from 'lucide-react';
import { useEffect, useEffectEvent, useState, type FormEvent, type ReactNode } from 'react';
import { addRegistryItems, delegateCoordination, getCompanyTeam, setCoordination, type CompanyTeam, type TeamUnit } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { pluralize } from '@/courseEditor/courseFormat';
import { PeoplePicker, readPickable, type PickablePerson } from './PeoplePicker';
import { getErrorMessage } from '@/lib/errorMessage';

/** Who it is about. */
export interface DelegatePerson { id: string; name: string; unitId: string | null }

interface Outcome {
  /** Something was given or taken: the message for the page, which reads its people again. */
  onDone: (message: string) => void | Promise<void>;
  onClose: () => void;
}

/** "Vila Velha, Serra e Cariacica". */
export const inWords = (names: string[]): string =>
  names.length < 2 ? names.join('') : `${names.slice(0, -1).join(', ')} e ${names[names.length - 1]}`;

const afterwards = 'Se a pessoa já estiver com a plataforma aberta, a gestão aparece ao atualizar a página ou em até 5 minutos.';
const peopleOf = (unit: TeamUnit) => pluralize(unit.people, 'pessoa', 'pessoas');
const toggled = (set: ReadonlySet<string>, id: string) => { const next = new Set(set); if (!next.delete(id)) next.add(id); return next; };

const ErrorNote = ({ children }: { children: ReactNode }) =>
  <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{children}</p>;

/** What the coordination gives, and what it does not. */
function WhatItGives() {
  const yes = ['acompanhar a unidade', 'cadastrar e liberar pessoas', 'montar e publicar treinamentos da unidade'];
  const no = ['as outras unidades', 'quem está sem unidade', 'identidade visual, plano e lista do RH'];
  const list = (title: string, items: string[], mark: ReactNode) => <div className="grid content-start gap-1">
    <strong className="text-[0.6875rem] font-semibold uppercase tracking-[0.06em] text-muted-foreground">{title}</strong>
    <ul className="m-0 grid list-none gap-1 p-0">{items.map(item => <li className="flex items-start gap-1.5" key={item}>{mark}{item}</li>)}</ul>
  </div>;
  return <div className="grid gap-3 rounded-lg bg-muted/60 p-3 text-sm leading-snug">
    <div className="grid grid-cols-2 gap-3 max-sm:grid-cols-1">
      {list('Passa a', yes, <Check aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-success" />)}
      {list('Não vê', no, <X aria-hidden="true" className="mt-0.5 size-4 shrink-0 text-muted-foreground" />)}
    </div>
    <p className="m-0 text-muted-foreground">O login, a senha e os treinamentos da pessoa continuam os mesmos.</p>
  </div>;
}

/** Who was left out of what was asked for many, and why. */
function KeptDialog({ kept, onClose }: { kept: { id: string; name: string; reason: string }[]; onClose: () => void }) {
  return <Dialog description="Os outros já coordenam. Estes ficaram de fora:" onClose={onClose} title="Nem todos receberam a coordenação">
    <div className="grid gap-4">
      <ul className="m-0 grid max-h-72 list-none gap-2 overflow-y-auto p-0">
        {kept.map(person => <li className="grid rounded-md bg-muted px-3 py-2 text-sm" key={person.id}><strong>{person.name}</strong><span className="text-muted-foreground">{person.reason}</span></li>)}
      </ul>
      <DialogActions><Button data-autofocus onClick={onClose}>Entendi</Button></DialogActions>
    </div>
  </Dialog>;
}

/** The first unit of a company that has none yet: nobody coordinates what does not exist. */
function FirstUnit({ onCreated }: { onCreated: (name: string) => Promise<void> }) {
  const [name, setName] = useState('');
  const [busy, setBusy] = useState(false);
  return <div className="grid gap-2 rounded-lg border border-dashed border-border p-3">
    <Field hint="Um coordenador cuida de uma unidade, e a empresa ainda não tem nenhuma." htmlFor="first-unit" label="Crie a primeira unidade">
      <div className="flex gap-2">
        <Input className="flex-1" id="first-unit" maxLength={100} onChange={event => setName(event.target.value)} placeholder="Ex.: Vila Velha" value={name} />
        <Button disabled={busy || !name.trim()} onClick={() => { setBusy(true); void onCreated(name.trim()).finally(() => setBusy(false)); }} type="button" variant="outline">{busy ? 'Criando...' : 'Criar'}</Button>
      </div>
    </Field>
  </div>;
}

function UnitBox({ unit, checked, hint, onToggle }: { unit: TeamUnit; checked: boolean; hint: string; onToggle: () => void }) {
  return <label className="m-0 flex min-h-11 cursor-pointer items-center gap-2.5 rounded-md px-2 py-1.5 text-sm leading-snug hover:bg-muted">
    <input checked={checked} className="size-4 shrink-0 accent-[var(--brand-primary)]" onChange={onToggle} type="checkbox" />
    <span className="grid min-w-0 flex-1">
      <strong className="font-semibold [overflow-wrap:anywhere]">{unit.name}</strong>
      <span className="text-xs text-muted-foreground">{hint}</span>
    </span>
    <span className="shrink-0 text-xs tabular-nums text-muted-foreground">{peopleOf(unit)}</span>
  </label>;
}

/** Which units the people chosen coordinate: one person's, exactly; many, each their own or all the same. */
function UnitsOfPeople({ people, team, onTeam, onBack, onClose, onDone }: Outcome & {
  people: DelegatePerson[]; team: CompanyTeam; onTeam: (team: CompanyTeam) => void; onBack?: () => void;
}) {
  const single = people.length === 1 ? people[0] : null;
  const had = single ? team.units.filter(unit => unit.coordinators.some(person => person.id === single.id)).map(unit => unit.id) : [];
  const units = team.units.filter(unit => unit.isActive || had.includes(unit.id));
  const nameOf = (id: string | null | undefined) => team.units.find(unit => unit.id === id)?.name ?? null;
  const isOffered = (id: string | null) => id !== null && units.some(unit => unit.id === id && unit.isActive);
  // the unit of the person comes marked; whoever already coordinates opens on what they have
  const [chosen, setChosen] = useState<ReadonlySet<string>>(() => new Set(had.length > 0 ? had : single && isOffered(single.unitId) ? [single.unitId!] : []));
  const [own, setOwn] = useState(!single);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [kept, setKept] = useState<{ message: string; list: { id: string; name: string; reason: string }[] } | null>(null);

  const left = had.filter(id => !chosen.has(id));
  const changed = single ? left.length > 0 || [...chosen].some(id => !had.includes(id)) : own ? people.some(person => isOffered(person.unitId)) : chosen.size > 0;
  const without = people.filter(person => !isOffered(person.unitId));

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

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      if (single) {
        const result = await setCoordination(single.id, [...chosen]);
        await onDone(result.units.length === 0 ? `${single.name} não coordena mais nenhuma unidade.`
          : `${single.name} agora coordena ${inWords(result.units.map(unit => unit.name))}. ${afterwards}`);
        return;
      }
      const result = await delegateCoordination(own ? { userIds: people.map(person => person.id), own: true } : { userIds: people.map(person => person.id), unitIds: [...chosen] });
      const message = result.delegated === 0 ? '' : `${pluralize(result.delegated, 'pessoa agora coordena', 'pessoas agora coordenam')} ${own ? 'a própria unidade' : inWords([...chosen].map(id => nameOf(id) ?? ''))}. Quem já estiver com a plataforma aberta vê a gestão ao atualizar a página ou em até 5 minutos.`;
      if (result.kept.length === 0) { await onDone(message); return; }
      setKept({ message, list: result.kept });
    } catch (failure) { setError(getErrorMessage(failure)); }
    setBusy(false);
  }

  if (kept) return <KeptDialog kept={kept.list} onClose={() => void onDone(kept.message)} />;

  const boxes = <div aria-label="Unidades" className="grid max-h-[min(20rem,40vh)] content-start overflow-y-auto rounded-md border border-border p-1" role="group">
    {units.map(unit => {
      const others = unit.coordinators.filter(person => person.id !== single?.id).map(person => person.name);
      const hint = [
        single && unit.id === single.unitId ? 'a unidade da pessoa' : null,
        others.length > 0 ? `já coordena: ${inWords(others)}` : !single || !had.includes(unit.id) ? 'sem coordenador' : null,
        !unit.isActive ? 'desativada' : null,
      ].filter(Boolean).join(' · ');
      return <UnitBox checked={chosen.has(unit.id)} hint={hint} key={unit.id} onToggle={() => setChosen(current => toggled(current, unit.id))} unit={unit} />;
    })}
  </div>;

  const removing = single !== null && had.length > 0 && chosen.size === 0;
  return <Dialog busy={busy} onClose={onClose} title={had.length > 0 ? 'Mudar coordenação' : 'Delegar coordenação'}
    description={single ? `${single.name} · ${nameOf(single.unitId) ? `trabalha em ${nameOf(single.unitId)}` : 'sem unidade'}` : pluralize(people.length, 'colaborador', 'colaboradores')}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      {error && <ErrorNote>{error}</ErrorNote>}
      {units.length === 0 && <FirstUnit onCreated={create} />}
      {units.length > 0 && single && <div className="grid gap-2">
        <p className="m-0 text-sm font-semibold">Quais unidades esta pessoa vai coordenar?</p>
        {boxes}
      </div>}
      {units.length > 0 && !single && <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-sm font-semibold">O que cada pessoa vai coordenar?</legend>
        <label className="m-0 flex cursor-pointer items-start gap-2.5 text-sm">
          <input checked={own} className="mt-0.5 size-4 shrink-0 accent-[var(--brand-primary)]" name="which" onChange={() => setOwn(true)} type="radio" />
          <span className="grid"><strong className="font-semibold">Cada uma coordena a própria unidade</strong>
            {own && without.length > 0 && <span className="text-xs text-muted-foreground">Ficam de fora, sem unidade: {inWords(without.slice(0, 6).map(person => person.name))}{without.length > 6 ? ` e mais ${without.length - 6}` : ''}.</span>}
          </span>
        </label>
        <label className="m-0 flex cursor-pointer items-start gap-2.5 text-sm">
          <input checked={!own} className="mt-0.5 size-4 shrink-0 accent-[var(--brand-primary)]" name="which" onChange={() => setOwn(false)} type="radio" />
          <strong className="font-semibold">Todas nestas unidades</strong>
        </label>
        {!own && boxes}
      </fieldset>}
      {left.length > 0
        ? <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm text-warning" role="note">A pessoa deixa de ver {inWords(left.map(id => nameOf(id) ?? ''))} agora. O que ela montou continua da unidade.</p>
        : <WhatItGives />}
      <DialogActions>
        {onBack && <Button disabled={busy} onClick={onBack} type="button" variant="ghost">Voltar</Button>}
        <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
        <Button disabled={busy || !changed} type="submit" variant={removing ? 'danger' : undefined}>{busy ? 'Salvando...' : removing ? 'Retirar coordenação' : had.length > 0 ? 'Salvar' : 'Delegar coordenação'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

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
      {error && <ErrorNote>{error}</ErrorNote>}
      <PeoplePicker first={person => now.some(item => item.id === person.id) || person.unitId === unit.id} label={`Quem coordena ${unit.name}`} onToggle={id => setChosen(current => toggled(current, id))} people={people} selected={chosen} />
      {removed.length > 0
        ? <p className="m-0 rounded-md bg-warning-soft px-3 py-2 text-sm text-warning" role="note">{inWords(removed.map(person => person.name))} {removed.length === 1 ? 'deixa' : 'deixam'} de ver {unit.name} agora. O que {removed.length === 1 ? 'montou' : 'montaram'} continua da unidade.</p>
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
