import { UserCheck } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { changeSignupLink, createSignupLink, type CompanyRegistry, type SignupLink, type SignupLinkChange } from '@/api';
import { sectorsOfUnit } from '@/collaborators/unitSectors';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { addDays, brasiliaEndOfDay, brasiliaToday } from '@/access/dates';
import { ErrorNote } from '@/components/ui/note';
import { useUnitScope } from '@/trainings/unitScope';
import { AskedFieldset, Choice } from './formPieces';
import { changeOf } from './linkText';
import { say } from './signupText';
import { whole } from '@/lib/format';
import { limits } from '@/lib/limits';

export default function LinkDialog({ link, registry, room, onClose, onSaved }: {
  link: SignupLink | null; registry: CompanyRegistry | null;
  /** How many more people fit in what the company bought; null is no limit. */
  room: number | null; onClose: () => void; onSaved: (link: SignupLink) => Promise<void>;
}) {
  // a coordinator's link is always of a unit of theirs, and lets nobody in by itself
  const { mine, unitId: own } = useUnitScope();
  const [form, setForm] = useState<SignupLinkChange>(() => (link ? changeOf(link) : {
    name: '', unitId: mine ? own : null, sectorId: null, rosterOnly: false, instant: false, direct: false, maxPeople: Math.min(room ?? 100, 20_000), expiresAt: brasiliaEndOfDay(addDays(brasiliaToday(), 15)), isOpen: true,
    registration: 'required', email: 'none', phone: 'none', picture: 'optional',
  }));
  const [day, setDay] = useState(() => brasiliaToday(new Date(link ? link.expiresAt : form.expiresAt)));
  const [places, setPlaces] = useState(String(form.maxPeople));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<SignupLinkChange>) => setForm(current => ({ ...current, ...part }));
  const units = registry?.units.filter(unit => unit.isActive || unit.id === form.unitId) ?? [];
  const sectors = sectorsOfUnit(registry, form.unitId, form.sectorId);

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    const data = { ...form, name: form.name.trim(), maxPeople: Number(places), expiresAt: link && day === brasiliaToday(new Date(link.expiresAt)) ? link.expiresAt : brasiliaEndOfDay(day) };
    try { await onSaved(link ? await changeSignupLink(link.id, data) : await createSignupLink(data)); } catch (failed) { setError(say(failed)); setBusy(false); }
  }

  return <Dialog busy={busy} description="Um link serve para muita gente, até o prazo ou as vagas acabarem." onClose={onClose} size="lg" title={link ? 'Editar link' : 'Novo link de cadastro'}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      <ErrorNote>{error}</ErrorNote>
      <div className="grid items-start gap-x-6 gap-y-4 sm:grid-cols-2">
      <div className="grid gap-4">
      <Field hint="Só a empresa vê, e sai no cartaz." htmlFor="link-name" label="Nome do link">
        <Input data-autofocus id="link-name" maxLength={limits.signupLinkName} onChange={event => change({ name: event.target.value })} placeholder="Ex.: Fábrica, turno da manhã" required value={form.name} />
      </Field>
      <div className="grid grid-cols-2 gap-4">
        <Field hint={room === null ? 'Quantas pessoas podem usar.' : `Restam ${whole(room)} acessos contratados.`} htmlFor="link-places" label="Vagas">
          <Input id="link-places" inputMode="numeric" max={20000} min={1} onChange={event => setPlaces(event.target.value)} required step={1} type="number" value={places} />
        </Field>
        <Field hint="Depois, o link fecha." htmlFor="link-day" label="Vale até">
          <Input id="link-day" max={addDays(brasiliaToday(), 364)} min={link ? undefined : brasiliaToday()} onChange={event => setDay(event.target.value)} required type="date" value={day} />
        </Field>
      </div>
      {units.length > 0 && <div className="grid grid-cols-2 gap-4">
        <Field hint="Fixa para todos deste link." htmlFor="link-unit" label="Unidade">
          <NativeSelect id="link-unit" onChange={event => change({ unitId: event.target.value || null, sectorId: null })} required={mine} value={form.unitId ?? ''}>
            <option value="">{mine ? 'Escolha a unidade' : 'A pessoa escolhe'}</option>{units.map(unit => <option data-no-translate key={unit.id} value={unit.id}>{unit.name}</option>)}
          </NativeSelect>
        </Field>
        <Field htmlFor="link-sector" label="Setor">
          <NativeSelect disabled={sectors.length === 0} id="link-sector" onChange={event => change({ sectorId: event.target.value || null })} value={form.sectorId ?? ''}>
            <option value="">A pessoa escolhe</option>{sectors.map(sector => <option data-no-translate key={sector.id} value={sector.id}>{sector.name}</option>)}
          </NativeSelect>
        </Field>
      </div>}
      </div>

      <div className="grid gap-4">
      {mine && <p className="m-0 flex items-start gap-2 rounded-md bg-accent px-3 py-2.5 text-[0.8125rem] leading-snug text-accent-foreground">
        <UserCheck aria-hidden="true" className="mt-px size-4 shrink-0" />Todos os que se cadastrarem por este link esperam você ou o administrador liberar.
      </p>}
      {!mine && <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem pode pedir</legend>
        <Choice checked={!form.rosterOnly} name="link-gate" onChange={() => change({ rosterOnly: false })} text="Quem não está na lista do RH também pede, e você vê o aviso." title="Quem tiver o link" />
        <Choice checked={form.rosterOnly} name="link-gate" onChange={() => change({ rosterOnly: true, direct: false, registration: 'required' })} text="Quem não está na lista não consegue nem pedir." title="Só quem está na lista do RH" />
      </fieldset>}
      {!mine && <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
        <legend className="mb-2 p-0 text-[0.8125rem] font-semibold">Quem entra</legend>
        <Choice checked={!form.instant && !form.direct} name="link-entry" onChange={() => change({ instant: false, direct: false })} text="Ninguém entra sem uma pessoa da empresa olhar. É o mais seguro." title="Todos esperam você liberar" />
        <Choice checked={form.instant && !form.direct} name="link-entry" onChange={() => change({ instant: true, direct: false, registration: 'required' })} text="Nome e login iguais aos da lista entram sem esperar. Os outros esperam." title="Quem está na lista do RH entra na hora" />
        <Choice checked={form.direct} name="link-entry" onChange={() => change({ direct: true, instant: false, rosterOnly: false, registration: 'required' })} text="A pessoa escreve nome, login e senha e já entra. Ninguém confere: entregue o link só a quem é da empresa." title="Cadastro direto: todos entram na hora" />
      </fieldset>}

      <AskedFieldset onChange={change} prefix="link" registrationFixed={form.rosterOnly || form.instant || form.direct} values={form} />
      </div>
      </div>

      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : link ? 'Salvar' : 'Criar link'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
