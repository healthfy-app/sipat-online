import { Check, Copy, Eye, EyeOff, KeyRound } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { addDays, brasiliaToday } from '@/access/dates';
import { generatePassword, passwordMinLength, passwordRulesHint } from '@/lib/passwordRules';
import { createPlatformCompany, type PlatformCompany, type PlatformCompanyData } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { companyAddress } from '@/addresses';
import { ErrorNote } from '@/components/ui/note';
import PlanSelect from './PlanSelect';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';
import { firstPlan } from '@/plans/planCatalog';

/** A company opens for 30 days from today in Brasília, unless the operation says otherwise. */
const newForm = (): PlatformCompanyData => ({ key: '', name: '', adminLoginIdentifier: '', adminDisplayName: '', adminPassword: '', plan: firstPlan, accessUntil: addDays(brasiliaToday(), 30) });

/** Sugere o identificador do portal a partir do nome (sem acentos, minúsculo, com hífens). */
function suggestKey(name: string) {
  return name.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase()
    .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 63);
}

export default function CreateCompanyDialog({
  onClose,
  onCreated,
}: {
  onClose: () => void;
  onCreated: (company: PlatformCompany) => Promise<void>;
}) {
  const [form, setForm] = useState(newForm);
  const [keyEdited, setKeyEdited] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState('');
  // the operator has to hand this password over, so it can be seen, generated and copied
  const [showPassword, setShowPassword] = useState(false);
  const [copied, setCopied] = useState(false);

  async function copyPassword() {
    try {
      await navigator.clipboard.writeText(form.adminPassword);
      setCopied(true);
    } catch {
      setShowPassword(true); // no clipboard access: at least show it so it can be copied by hand
    }
  }

  const update = (field: Exclude<keyof PlatformCompanyData, 'plan' | 'maxPeople' | 'accessUntil'>, value: string) => setForm((current) => ({ ...current, [field]: value }));

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');
    setIsSaving(true);
    try {
      const company = await createPlatformCompany({
        ...form,
        key: form.key.trim().toLowerCase(),
        name: form.name.trim(),
        adminLoginIdentifier: form.adminLoginIdentifier.trim(),
        adminDisplayName: form.adminDisplayName.trim(),
      });
      await onCreated(company);
    } catch (saveError) {
      setError(getErrorMessage(saveError));
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <Dialog busy={isSaving} description="A empresa já nasce com o administrador que vai cuidar dos treinamentos dela." onClose={onClose} size="lg" title="Nova empresa">
      <form className="grid gap-5" onSubmit={handleSubmit}>
        <ErrorNote>{error}</ErrorNote>
        <fieldset className="m-0 grid gap-4 border-0 p-0 sm:grid-cols-2">
          <legend className="mb-3 p-0 text-xs font-bold uppercase tracking-[0.06em] text-muted-foreground">Empresa</legend>
          <Field htmlFor="company-name" label="Nome da empresa">
            <Input autoComplete="organization" data-autofocus id="company-name" maxLength={limits.companyName} required value={form.name}
              onChange={(event) => {
                update('name', event.target.value);
                if (!keyEdited) update('key', suggestKey(event.target.value));
              }} />
          </Field>
          <Field hint={<>Endereço do portal: <strong className="font-semibold text-foreground">{companyAddress(form.key.trim().toLowerCase() || 'identificador')}</strong></>}
            htmlFor="company-key" label="Identificador do portal">
            <Input autoCapitalize="none" autoComplete="off" id="company-key" maxLength={limits.companyKey}
              pattern="[A-Za-z0-9]+([A-Za-z0-9-]*[A-Za-z0-9])?" required
              title="Use letras, números e hífen; não comece ou termine com hífen." value={form.key}
              onChange={(event) => { setKeyEdited(true); update('key', event.target.value); }} />
          </Field>
        </fieldset>
        <fieldset className="m-0 grid gap-3 border-0 p-0">
          <legend className="mb-3 p-0 text-xs font-bold uppercase tracking-[0.06em] text-muted-foreground">Plano contratado</legend>
          <PlanSelect disabled={isSaving} id="company-plan" onChange={(plan) => setForm((current) => ({ ...current, plan }))} value={form.plan ?? firstPlan} />
          <p className="m-0 text-xs text-muted-foreground">O plano define o que a empresa pode personalizar. Ela não vê o nome do plano; só as opções que ele libera.</p>
          <Field hint="Quantas pessoas podem ter acesso, com o administrador, como foi vendido. Em branco, sem limite." htmlFor="company-max-people" label="Limite de pessoas">
            <Input className="max-w-40" id="company-max-people" inputMode="numeric" max={1000000} min={1} step={1} type="number"
              value={form.maxPeople ?? ''} onChange={(event) => setForm((current) => ({ ...current, maxPeople: event.target.value ? Number(event.target.value) : null }))} />
          </Field>
        </fieldset>
        <fieldset className="m-0 grid gap-3 border-0 p-0">
          <legend className="mb-3 p-0 text-xs font-bold uppercase tracking-[0.06em] text-muted-foreground">Prazo de uso</legend>
          <Field hint="O último dia em que a empresa fica aberta. Começa em hoje mais 30 dias." htmlFor="company-access-until" label="Aberta até">
            <div className="flex flex-wrap items-center gap-3">
              <Input className="w-auto" disabled={form.accessUntil === null} id="company-access-until" onChange={(event) => setForm((current) => ({ ...current, accessUntil: event.target.value || null }))} type="date" value={form.accessUntil ?? ''} />
              <label className="flex items-center gap-2 text-sm"><input checked={form.accessUntil === null} onChange={(event) => setForm((current) => ({ ...current, accessUntil: event.target.checked ? null : addDays(brasiliaToday(), 30) }))} type="checkbox" />Sem prazo</label>
            </div>
          </Field>
        </fieldset>
        <fieldset className="m-0 grid gap-4 border-0 p-0 sm:grid-cols-2">
          <legend className="mb-3 p-0 text-xs font-bold uppercase tracking-[0.06em] text-muted-foreground">Administrador</legend>
          <Field htmlFor="first-admin-name" label="Nome do administrador">
            <Input autoComplete="name" id="first-admin-name" maxLength={limits.personName} required value={form.adminDisplayName}
              onChange={(event) => update('adminDisplayName', event.target.value)} />
          </Field>
          <Field htmlFor="first-admin-login" label="Login do administrador">
            <Input autoComplete="username" id="first-admin-login" maxLength={limits.login} required value={form.adminLoginIdentifier}
              onChange={(event) => update('adminLoginIdentifier', event.target.value)} />
          </Field>
          <Field className="sm:col-span-2" hint={`${passwordRulesHint} Entregue por um canal seguro: a senha não será exibida novamente.`}
            htmlFor="first-admin-password" label="Senha inicial temporária">
            <div className="flex flex-wrap items-center gap-2">
              <div className="relative min-w-0 flex-[1_1_14rem]">
                <Input autoComplete="new-password" className="pr-20 font-mono" id="first-admin-password" minLength={passwordMinLength} required
                  type={showPassword ? 'text' : 'password'} value={form.adminPassword}
                  onChange={(event) => { update('adminPassword', event.target.value); setCopied(false); }} />
                <Button aria-label={showPassword ? 'Ocultar senha' : 'Mostrar senha'} aria-pressed={showPassword}
                  className="absolute top-1/2 right-1 -translate-y-1/2" onClick={() => setShowPassword((visible) => !visible)} size="sm" type="button" variant="ghost">
                  {showPassword ? <EyeOff /> : <Eye />} {showPassword ? 'Ocultar' : 'Mostrar'}
                </Button>
              </div>
              <Button disabled={isSaving} onClick={() => { update('adminPassword', generatePassword()); setShowPassword(true); setCopied(false); }} type="button" variant="outline">
                <KeyRound /> Gerar senha
              </Button>
              <Button disabled={!form.adminPassword} onClick={() => void copyPassword()} type="button" variant="outline">
                {copied ? <Check /> : <Copy />} {copied ? 'Copiada' : 'Copiar'}
              </Button>
            </div>
          </Field>
        </fieldset>
        <DialogActions>
          <Button disabled={isSaving} onClick={onClose} variant="outline">Cancelar</Button>
          <Button disabled={isSaving} type="submit">{isSaving ? 'Cadastrando...' : 'Cadastrar empresa'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
