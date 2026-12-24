import { Presentation } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { openPartnerDemo } from './api';
import { limits } from '@/lib/limits';
import { topPlan } from '@/plans/planCatalog';
import { useSending } from '@/lib/useSending';
import { portalKey } from '@/companies/portalKey';
import { companyHost } from '@/addresses';
import { FormDialogActions } from '@/components/ui/form-dialog-actions';

/**
 * The invitation to open the partner's demonstration company, while it has none: a company of its own, free, in the
 * fullest plan, to show the platform to whoever it is selling to. Opened, it is one more card on the panel.
 */
export default function PartnerDemoCard({ partner, onOpened }: { partner: string; onOpened: () => void }) {
  const [open, setOpen] = useState(false);
  const [name, setName] = useState(`${partner} Demonstração`);
  const [key, setKey] = useState('');
  const [touched, setTouched] = useState(false);
  const { busy, error, send } = useSending();
  const shownKey = touched ? key : portalKey(name);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await send(async () => {
      await openPartnerDemo({ name: name.trim(), key: shownKey });
      setOpen(false);
      onOpened();
    });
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
            <Field hint={shownKey ? companyHost(shownKey) : 'O começo do endereço.'} htmlFor="demo-key" label="Endereço">
              <Input id="demo-key" maxLength={limits.companyKey} onChange={event => { setTouched(true); setKey(portalKey(event.target.value)); }} required value={shownKey} />
            </Field>
            <FormDialogActions action="Abrir empresa" busy={busy} busyAction="Abrindo..." onCancel={() => setOpen(false)} />
          </form>
        </Dialog>
      )}
    </section>
  );
}
