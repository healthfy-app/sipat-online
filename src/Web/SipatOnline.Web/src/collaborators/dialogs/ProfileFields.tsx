import type { CompanyRegistry, ParticipantProfile } from '@/api';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { useUnitScope } from '@/trainings/audience/unitScope';
import type { CollaboratorDraft } from '@/collaborators/collaboratorChanges';
import { sectorsOfUnit } from './unitSectors';

/** The record of a collaborator: registration, contact, and where they work. */
export function ProfileFields({ draft, profile, registry, keepsEmail = false, onChange }: {
  draft: CollaboratorDraft; profile: ParticipantProfile; registry?: CompanyRegistry | null; onChange: (part: Partial<CollaboratorDraft>) => void;
  /** The e-mail is only read: whoever is signed in would be refused. */
  keepsEmail?: boolean;
}) {
  // who looks after only some units moves people between them, and to none of the others
  const { mine } = useUnitScope();
  // unit and sector are chosen, never typed, and the sectors offered are the ones of the unit chosen: no room for a
  // sector the unit does not have, or for the same sector written two ways
  const initialUnit = profile.unitId ?? '';
  const initialSector = profile.sectorId ?? '';
  const unitOptions = (registry?.units ?? []).filter(item => item.isActive || item.id === initialUnit);
  // the sector the person is in stays in view while the unit is still the one they were in
  const sectorsIn = (unitId: string) => sectorsOfUnit(registry, unitId || null, unitId === initialUnit ? initialSector : null);
  const sectorOptions = sectorsIn(draft.unit);
  const chooseUnit = (next: string) => {
    // a sector the new unit does not have cannot follow the person there
    onChange(sectorsIn(next).some(item => item.id === draft.sector) ? { unit: next } : { unit: next, sector: '' });
  };

  return <>
    <div className="grid grid-cols-[2fr_3fr] items-end gap-3 max-[480px]:grid-cols-1">
      <Field htmlFor="edit-registration" label="Matrícula">
        <Input autoCapitalize="characters" autoComplete="off" id="edit-registration" maxLength={limits.registration} onChange={event => onChange({ registration: event.target.value })} value={draft.registration} />
      </Field>
      <Field htmlFor="edit-phone" label="Telefone">
        <Input autoComplete="off" id="edit-phone" inputMode="tel" maxLength={32} onChange={event => onChange({ phone: event.target.value })} type="tel" value={draft.phone} />
      </Field>
    </div>
    <Field hint={keepsEmail ? 'Só a SIPAT Online ou a própria pessoa muda o e-mail de um administrador.' : undefined} htmlFor="edit-email" label="E-mail">
      <Input autoCapitalize="none" autoComplete="off" className={keepsEmail ? 'bg-muted/60 text-muted-foreground' : undefined} id="edit-email" maxLength={limits.email}
        onChange={event => onChange({ email: event.target.value })} readOnly={keepsEmail} type="email" value={draft.email} />
    </Field>
    <Field htmlFor="edit-unit" label="Unidade">
      <NativeSelect id="edit-unit" onChange={event => chooseUnit(event.target.value)} value={draft.unit}>
        {!mine && <option value="">Sem unidade</option>}
        {unitOptions.map(item => <option data-no-translate key={item.id} value={item.id}>{item.name}</option>)}
      </NativeSelect>
    </Field>
    <Field htmlFor="edit-sector" label="Setor"
      hint={!draft.unit ? 'Escolha a unidade para ver os setores dela.' : sectorOptions.length === 0 ? `Esta unidade ainda não tem setores. Crie em ${mine ? '“Setores”, no nome da unidade.' : 'Cadastro.'}` : undefined}>
      <NativeSelect disabled={sectorOptions.length === 0} id="edit-sector" onChange={event => onChange({ sector: event.target.value })} value={draft.sector}>
        <option value="">Sem setor</option>
        {sectorOptions.map(item => <option data-no-translate key={item.id} value={item.id}>{item.name}</option>)}
      </NativeSelect>
    </Field>
  </>;
}
