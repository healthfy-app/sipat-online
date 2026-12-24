import { removeDirectSale, type FinanceCompanyRow, type FinanceSale } from '@/api';
import { dayLabel } from '@/access/dates';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { ErrorNote } from '@/components/ui/note';
import { useSending } from '@/lib/useSending';
import { money } from './format';

/** The last word before a sale written by hand leaves the accounts. */
export function RemoveSaleDialog({ company, sale, onClose, onRemoved }: {
  company: FinanceCompanyRow; sale: FinanceSale; onClose: () => void; onRemoved: (message: string) => void;
}) {
  const { busy, error, send } = useSending();
  const remove = () => send(async () => {
    await removeDirectSale(sale.id);
    onRemoved('Venda excluída.');
  });

  return <Dialog busy={busy} description={`${money(sale.value)} da ${company.name}, de ${dayLabel(sale.day)}. Ela sai das contas e da projeção, e não dá para desfazer.`}
    onClose={onClose} size="sm" title="Excluir esta venda?">
    <ErrorNote className="mb-4">{error}</ErrorNote>
    <DialogActions>
      <Button data-autofocus disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
      <Button disabled={busy} onClick={() => void remove()} variant="danger">{busy ? 'Excluindo...' : 'Excluir venda'}</Button>
    </DialogActions>
  </Dialog>;
}
