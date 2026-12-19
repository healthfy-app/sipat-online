import { useState, type FormEvent } from 'react';
import type { PlatformCompanyOverview } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { getErrorMessage } from '@/courseEditor/courseFormat';
import { linkCompanyToPartner, type PartnerOverview } from './api';

/**
 * Puts a company that has no partner under this one. Until the site sells through partners, the operation does it here;
 * a company already under another partner is left out (it is unlinked there first).
 */
export default function LinkCompanyDialog({ partner, companies, onClose, onLinked }: {
  partner: PartnerOverview;
  companies: PlatformCompanyOverview[];
  onClose: () => void;
  onLinked: (company: string) => Promise<void>;
}) {
  const free = companies.filter(company => !company.partnerId && !company.isDemo).sort((a, b) => a.name.localeCompare(b.name, 'pt-BR'));
  const [companyId, setCompanyId] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const company = free.find(item => item.id === companyId);
    if (!company) return;
    setBusy(true); setError('');
    try {
      await linkCompanyToPartner(company.id, partner.id);
      await onLinked(company.name);
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Dialog busy={busy} description={`A empresa passa a aparecer no painel da ${partner.name}, e os gestores dela podem entrar.`} onClose={onClose} title="Vincular empresa ao parceiro">
      <form className="grid gap-4" onSubmit={submit}>
        {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
        <Field htmlFor="link-company" label="Empresa">
          <NativeSelect data-autofocus id="link-company" onChange={event => setCompanyId(event.target.value)} required value={companyId}>
            <option value="">{free.length === 0 ? 'Nenhuma empresa sem parceiro' : 'Escolha a empresa'}</option>
            {free.map(company => <option key={company.id} value={company.id}>{company.name}</option>)}
          </NativeSelect>
        </Field>
        <DialogActions>
          <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
          <Button disabled={busy || !companyId} type="submit">{busy ? 'Vinculando...' : 'Vincular empresa'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
