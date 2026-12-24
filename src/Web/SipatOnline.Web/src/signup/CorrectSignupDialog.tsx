import { useEffect, useState, type FormEvent } from 'react';
import { correctSignup, type CompanyRegistry, type SignupWaiting } from '@/api';
import { sectorsOfUnit } from '@/collaborators/unitSectors';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { useUnitScope } from '@/trainings/unitScope';
import { say } from './signupText';
import { companyRegistry } from '@/collaborators/companyPeople';
import { ErrorNote } from '@/components/ui/note';
import { limits } from '@/lib/limits';

/** A name or a number typed wrong, put right before letting the person in: the login follows the registration. A coordinator keeps them in a unit of theirs. */
export default function CorrectDialog({ person, onClose, onSaved }: { person: SignupWaiting; onClose: () => void; onSaved: () => Promise<void> }) {
  const { mine } = useUnitScope();
  const [form, setForm] = useState({ name: person.name, registration: person.registration ?? '', unitId: person.unitId ?? '', sectorId: person.sectorId ?? '' });
  const [registry, setRegistry] = useState<CompanyRegistry | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => { companyRegistry().then(setRegistry, () => undefined); }, []);
  const units = registry?.units.filter(unit => unit.isActive || unit.id === person.unitId) ?? [];
  const sectors = sectorsOfUnit(registry, form.unitId || null, person.unitId === (form.unitId || null) ? person.sectorId : null);

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await correctSignup(person.id, { name: form.name, registration: form.registration.trim() || null, unitId: form.unitId || null, sectorId: form.sectorId || null });
      await onSaved();
    } catch (failed) { setError(say(failed)); } finally { setBusy(false); }
  }
  return <Dialog busy={busy} description="A pessoa continua esperando. Se a matrícula mudar, o login muda junto, e a tela dela mostra o novo." onClose={onClose} title="Corrigir os dados">
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      <ErrorNote>{error}</ErrorNote>
      <Field htmlFor="signup-name" label="Nome completo"><Input data-autofocus id="signup-name" maxLength={limits.personName} onChange={event => setForm({ ...form, name: event.target.value })} required value={form.name} /></Field>
      <Field htmlFor="signup-registration" label="Matrícula"><Input id="signup-registration" maxLength={limits.registration} onChange={event => setForm({ ...form, registration: event.target.value })} value={form.registration} /></Field>
      {units.length > (mine ? 1 : 0) && <Field htmlFor="signup-unit" label="Unidade">
        <NativeSelect id="signup-unit" onChange={event => setForm({ ...form, unitId: event.target.value, sectorId: '' })} value={form.unitId}>
          {!mine && <option value="">Sem unidade</option>}{units.map(unit => <option data-no-translate key={unit.id} value={unit.id}>{unit.name}</option>)}
        </NativeSelect>
      </Field>}
      {sectors.length > 0 && <Field htmlFor="signup-sector" label="Setor">
        <NativeSelect id="signup-sector" onChange={event => setForm({ ...form, sectorId: event.target.value })} value={form.sectorId}>
          <option value="">Sem setor</option>{sectors.map(sector => <option data-no-translate key={sector.id} value={sector.id}>{sector.name}</option>)}
        </NativeSelect>
      </Field>}
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : 'Salvar'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
