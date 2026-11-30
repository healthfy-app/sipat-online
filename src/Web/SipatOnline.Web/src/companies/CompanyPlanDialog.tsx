import { useState } from 'react';
import { changeCompanyPlan, type CompanyPlan } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import PlanSelect from './PlanSelect';

/** Where the operation changes the plan of a company. `companyName` says which one, where the page does not. */
export default function CompanyPlanDialog({ companyId, companyName, plan, onClose, onChanged }: {
  companyId: string; companyName?: string; plan: CompanyPlan; onClose: () => void; onChanged: (plan: CompanyPlan) => void;
}) {
  const [chosen, setChosen] = useState<CompanyPlan>(plan);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function save() {
    setBusy(true); setError('');
    try {
      await changeCompanyPlan(companyId, chosen);
      onChanged(chosen);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="O plano define o que a empresa pode personalizar." onClose={onClose} title={companyName ? `Plano da ${companyName}` : 'Plano da empresa'}>
    <div className="grid gap-4">
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      <PlanSelect disabled={busy} onChange={setChosen} value={chosen} />
    </div>
    <DialogActions>
      <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
      <Button disabled={busy || chosen === plan} onClick={() => void save()}>{busy ? 'Salvando...' : 'Salvar plano'}</Button>
    </DialogActions>
  </Dialog>;
}
