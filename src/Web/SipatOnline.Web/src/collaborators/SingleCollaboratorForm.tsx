import type { FormEvent } from 'react';
import { Button } from '@/components/ui/button';
import { DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input, NativeSelect } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import { passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { later } from './collaboratorImport';
import type { useCollaboratorForm } from './useCollaboratorForm';

/** One collaborator typed by hand. */
export default function SingleCollaboratorForm({ fields: { form, field, activeUnits, onlyUnit, formUnitId, activeSectors }, mine, busy, onSubmit, onClose }: {
  fields: ReturnType<typeof useCollaboratorForm>; mine: boolean; busy: boolean;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void; onClose: () => void;
}) {
  return <form className="grid gap-4" onSubmit={onSubmit}>
    <Field htmlFor="add-name" label="Nome">
      <Input autoComplete="off" data-autofocus id="add-name" maxLength={limits.personName} required {...field('name')} />
    </Field>
    <Field htmlFor="add-registration" label="Matrícula (opcional)">
      <Input autoComplete="off" id="add-registration" maxLength={limits.registration} {...field('registrationNumber')} />
    </Field>
    <Field hint="Se ficar em branco, usamos a matrícula ou criamos um login." htmlFor="add-login" label="Login (opcional)">
      <Input autoCapitalize="none" autoComplete="off" id="add-login" maxLength={limits.login} {...field('login')} />
    </Field>
    <Field htmlFor="add-email" label="E-mail">
      <Input autoComplete="off" id="add-email" maxLength={limits.email} type="email" {...field('email')} />
    </Field>
    <Field htmlFor="add-phone" label="Telefone">
      <Input autoComplete="off" id="add-phone" inputMode="tel" maxLength={30} {...field('phone')} />
    </Field>
    {activeUnits.length > 0 && <Field htmlFor="add-unit" label="Unidade"
      hint={form.unit === later ? 'Sem unidade, a pessoa não aparece para nenhum coordenador e só recebe o que é da empresa inteira.' : undefined}>
      <NativeSelect disabled={onlyUnit !== null} id="add-unit" required {...field('unit')}>
        <option value="">Escolha a unidade</option>
        {activeUnits.map(unit => <option data-no-translate key={unit.id} value={unit.name}>{unit.name}</option>)}
        {!mine && <option value={later}>Definir depois</option>}
      </NativeSelect>
    </Field>}
    {activeUnits.length > 0 && <Field hint={!formUnitId ? 'Escolha a unidade para ver os setores dela.' : activeSectors.length === 0 ? `Esta unidade ainda não tem setores. Crie em ${mine ? '“Setores”, no nome da unidade.' : 'Cadastro.'}` : undefined} htmlFor="add-sector" label="Setor">
      <NativeSelect disabled={activeSectors.length === 0} id="add-sector" {...field('sector')}>
        <option value="">Sem setor</option>
        {activeSectors.map(sector => <option data-no-translate key={sector.id} value={sector.name}>{sector.name}</option>)}
      </NativeSelect>
    </Field>}
    <Field hint={passwordRulesHint} htmlFor="add-password" label="Senha inicial">
      <Input autoComplete="new-password" id="add-password" minLength={passwordMinLength} required type="password" {...field('password')} />
    </Field>
    <DialogActions>
      <Button disabled={busy} onClick={onClose} type="button" variant="outline">Cancelar</Button>
      <Button disabled={busy} type="submit">{busy ? 'Criando...' : 'Adicionar colaborador'}</Button>
    </DialogActions>
  </form>;
}
