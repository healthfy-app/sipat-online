import { useState, type FormEvent } from 'react';
import { changeCompanyPlan, changePeopleLimit, type CompanyPlan, type PlatformCompanyOverview } from '@/api';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote, WarningNote } from '@/components/ui/note';
import PlanSelect from '@/companies/plan/PlanSelect';
import { getErrorMessage } from '@/lib/errorMessage';
import { whole } from '@/lib/format';
import { limits } from '@/lib/limits';
import { FormDialogActions } from '@/components/ui/form-dialog-actions';

/** What was sold to a company, in one window: its plan and how many people it may have. */
export default function CompanyContractDialog({ company, onClose, onChanged }: {
  company: PlatformCompanyOverview;
  /** `changed`: something was saved before the window was closed. */
  onClose: (changed: boolean) => void;
  onChanged: (plan: CompanyPlan, limit: number | null) => void;
}) {
  const limit = company.maxPeople ?? null;
  const used = company.employeeCount;
  // what is on the server: the plan may be saved and the limit refused, and the plan is then not sent again
  const [savedPlan, setSavedPlan] = useState(company.plan);
  const [plan, setPlan] = useState(savedPlan);
  const [text, setText] = useState(limit === null ? '' : String(limit));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const next = text.trim() ? Number(text) : null;
  const close = () => onClose(savedPlan !== company.plan);

  async function save(event: FormEvent) {
    event.preventDefault();
    setBusy(true); setError('');
    let planSaved = false;
    try {
      if (plan !== savedPlan) {
        await changeCompanyPlan(company.id, plan);
        setSavedPlan(plan);
        planSaved = true;
      }
      if (next !== limit) await changePeopleLimit(company.id, next);
      onChanged(plan, next);
    } catch (failure) {
      setError(`${planSaved ? 'O plano foi salvo, mas o limite não. ' : ''}${getErrorMessage(failure)}`);
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="O plano define o que a empresa pode personalizar. O limite é quantas pessoas podem ter acesso, com administradores e coordenadores; quem está inativo não conta."
    onClose={close} title={`Plano e limite da ${company.name}`}>
    <form className="grid gap-4" onSubmit={event => void save(event)}>
      <ErrorNote>{error}</ErrorNote>
      <PlanSelect disabled={busy} onChange={setPlan} value={plan} />
      <Field hint={`Em uso agora: ${whole(used)}. Em branco, sem limite.`} htmlFor="contract-limit" label="Limite de pessoas">
        <Input className="max-w-40" disabled={busy} id="contract-limit" inputMode="numeric" max={limits.companyPeople} min={1} onChange={event => setText(event.target.value)} step={1} type="number" value={text} />
      </Field>
      {next !== null && next < used && <WarningNote>
        A empresa já tem {whole(used)}. Ninguém perde o acesso, mas ninguém novo entra até ficar abaixo de {whole(next)}.
      </WarningNote>}
      <FormDialogActions action="Salvar" busy={busy} busyAction="Salvando..." disabled={plan === savedPlan && next === limit} onCancel={close} />
    </form>
  </Dialog>;
}
