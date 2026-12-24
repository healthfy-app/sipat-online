import { Presentation } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { openPartnerDemo } from './api';
import { getErrorMessage } from '@/lib/errorMessage';
import { limits } from '@/lib/limits';
import { topPlan } from '@/plans/planCatalog';

const keyOf = (name: string) => name.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase()
  .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 40);

/**
 * The invitation to open the partner's demonstration company, while it has none: a company of its own, free, in the
 * fullest plan, to show the platform to whoever it is selling to. Opened, it is one more card on the panel.
 */
export default function PartnerDemoCard({ partner, onOpened }: { partner: string; onOpened: () => void }) {
  const [open, setOpen] = useState(false);
  const [name, setName] = useState(`${partner} Demonstração`);
  const [key, setKey] = useState('');
  const [touched, setTouched] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const shownKey = touched ? key : keyOf(name);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      await openPartnerDemo({ name: name.trim(), key: shownKey });
      setOpen(false);
      onOpened();
    } catch (failure) {
      setError(getErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  return (
    <section aria-label="Empresa de demonstração" className="flex flex-wrap items-center gap-x-6 gap-y-4 rounded-2xl border border-dashed border-primary/40 bg-accent/40 p-6 max-sm:p-4">
      <span className="grid size-12 shrink-0 place-items-center rounded-xl bg-primary text-primary-foreground"><Presentation aria-hidden="true" className="size-6" /></span>
      <div className="grid min-w-0 flex-[1_1_18rem] gap-1">
        <h2 className="m-0 text-lg font-semibold tracking-tight">Mostre a plataforma antes de vender</h2>
        <p className="m-0 text-sm text-muted-foreground">Abra a sua empresa de demonstração: sem custo, no plano {topPlan}, com espaço para 20 pessoas. Você entra nela como em qualquer empresa sua.</p>
      </div>
      <Button className="max-sm:w-full" onClick={() => setOpen(true)}>Abrir empresa de demonstração</Button>
      {open && (
        <Dialog busy={busy} description="Ela aparece no seu painel, marcada como demonstração, pronta para montar um treinamento de exemplo." onClose={() => setOpen(false)} title="Empresa de demonstração">
          <form className="grid gap-4" onSubmit={submit}>
            <ErrorNote>{error}</ErrorNote>
            <Field htmlFor="demo-name" label="Nome da empresa">
              <Input data-autofocus id="demo-name" maxLength={limits.companyName} onChange={event => setName(event.target.value)} required value={name} />
            </Field>
            <Field hint={shownKey ? `${shownKey}.sipatonline.com` : 'O começo do endereço.'} htmlFor="demo-key" label="Endereço">
              <Input id="demo-key" maxLength={limits.companyKey} onChange={event => { setTouched(true); setKey(keyOf(event.target.value)); }} required value={shownKey} />
            </Field>
            <DialogActions>
              <Button disabled={busy} onClick={() => setOpen(false)} variant="outline">Cancelar</Button>
              <Button disabled={busy} type="submit">{busy ? 'Abrindo...' : 'Abrir empresa'}</Button>
            </DialogActions>
          </form>
        </Dialog>
      )}
    </section>
  );
}
