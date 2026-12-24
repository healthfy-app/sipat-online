import type { FinanceCompanyRow, FinanceReport, FinanceSale } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field } from '@/components/ui/field';
import { NativeSelect, Textarea } from '@/components/ui/input';
import { ErrorNote } from '@/components/ui/note';
import { limits } from '@/lib/limits';
import { SaleAmountFields, SaleDayFields } from './SaleFields';
import { SaleValueNote } from './SaleValueNote';
import { useSaleForm } from './useSaleForm';

/** What the dialog is open for: a new sale (of a company already chosen, or of one to choose) or a sale being changed. */
export interface SaleTarget { company: FinanceCompanyRow | null; sale: FinanceSale | null }

function titleOf({ sale, company }: SaleTarget) {
  if (sale) return `Alterar venda da ${company?.name ?? 'empresa'}`;
  return company ? `Registrar venda para a ${company.name}` : 'Registrar venda';
}

/** Where the operation writes down a sale made outside the site, or corrects one: who bought, how much, for how many people and when. */
export function SaleDialog({ report, target, onClose, onSaved }: {
  report: FinanceReport; target: SaleTarget; onClose: () => void; onSaved: (message: string) => void;
}) {
  const form = useSaleForm(report, target, onSaved);
  const { busy, error, checked, wrong, choices, companyId, setCompanyId, company, value, each, table, beyond, note, setNote, save } = form;

  return <Dialog busy={busy} description="Uma venda feita fora do site. As pagas pelo site entram sozinhas." onClose={onClose} size="lg"
    title={titleOf(target)}>
    <form className="grid gap-4" noValidate onSubmit={event => void save(event)}>
      <ErrorNote>{error}</ErrorNote>
      {!target.company && <Field error={checked ? wrong.company : ''} htmlFor="sale-company" label="Empresa">
        <NativeSelect data-autofocus id="sale-company" onChange={event => setCompanyId(event.target.value)} value={companyId}>
          <option value="">Escolha a empresa</option>
          {choices.map(item => <option data-no-translate={item.isActive || undefined} key={item.id} value={item.id ?? ''}>{item.name}{item.isActive ? '' : ' (inativa)'}</option>)}
        </NativeSelect>
      </Field>}
      <SaleAmountFields autoFocused={!!target.company} form={form} />
      {each !== null && <SaleValueNote beyond={beyond} company={company} each={each} table={table} value={value} />}
      <SaleDayFields form={form} />
      <Field hint={`${note.length} de ${limits.saleNote}`} htmlFor="sale-note" label="Observação (opcional)">
        <Textarea id="sale-note" maxLength={limits.saleNote} onChange={event => setNote(event.target.value)} placeholder="Como foi fechada, forma de pagamento, nota fiscal..." rows={2} value={note} />
      </Field>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : target.sale ? 'Salvar alteração' : 'Registrar venda'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}
