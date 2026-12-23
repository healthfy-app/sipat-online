import { useState, type FormEvent } from 'react';
import { changeDirectSale, registerDirectSale, removeDirectSale, type FinanceCompanyRow, type FinanceReport, type FinanceSale } from '@/api';
import { Button } from '@/components/ui/button';
import { Dialog, DialogActions } from '@/components/ui/dialog';
import { Field, Switch } from '@/components/ui/field';
import { Input, NativeSelect, Textarea } from '@/components/ui/input';
import { money, moneyField, parseMoney, perPerson, sitePriceOf } from './format';
import { getErrorMessage } from '@/lib/errorMessage';
import { whole } from '@/lib/format';
import { dayLabel } from '@/access/dates';

/** What the dialog is open for: a new sale (of a company already chosen, or of one to choose) or a sale being changed. */
export interface SaleTarget { company: FinanceCompanyRow | null; sale: FinanceSale | null }

// the limits the server keeps (DirectSaleRules): the form says them before the trip
const maximumValue = 9_999_999.99;
const maximumPeople = 1_000_000;
const noteLength = 300;
const firstDay = '2020-01-01';
const yearsAhead = 5;
/** A sale whose company is gone keeps no company to send; the server does not move a sale between companies anyway. */
const noCompany = '00000000-0000-0000-0000-000000000000';

/** Where the operation writes down a sale made outside the site, or corrects one: who bought, how much, for how many people and when. */
export function SaleDialog({ report, target, onClose, onSaved }: {
  report: FinanceReport; target: SaleTarget; onClose: () => void; onSaved: (message: string) => void;
}) {
  const { sale } = target;
  const choices = report.companies.filter(company => company.id).sort((a, b) => Number(b.isActive) - Number(a.isActive) || a.name.localeCompare(b.name, 'pt-BR'));
  const [companyId, setCompanyId] = useState(target.company?.id ?? '');
  const [valueText, setValueText] = useState(sale ? moneyField(sale.value) : '');
  const [peopleText, setPeopleText] = useState(sale ? String(sale.people) : '');
  const [day, setDay] = useState(sale?.day ?? report.today);
  const [received, setReceived] = useState(sale?.received ?? true);
  const [note, setNote] = useState(sale?.note ?? '');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [checked, setChecked] = useState(false);

  const company = target.company ?? choices.find(item => item.id === companyId) ?? null;
  const value = parseMoney(valueText);
  const people = /^\d+$/.test(peopleText.trim()) ? Number(peopleText) : null;
  const lastDay = `${Number(report.today.slice(0, 4)) + yearsAhead}${report.today.slice(4)}`;
  const ahead = day > report.today;
  const wrong = {
    company: !sale && !company ? 'Escolha a empresa.' : '',
    value: value === null || value > maximumValue ? 'Escreva o valor em reais, como 2.400,00.' : '',
    people: people === null || people < 1 || people > maximumPeople ? `Escreva quantas pessoas, de 1 a ${whole(maximumPeople)}.` : '',
    day: !/^\d{4}-\d{2}-\d{2}$/.test(day) || day < firstDay || day > lastDay ? 'Escolha uma data de 2020 em diante, até cinco anos à frente.' : '',
  };
  const each = value !== null && people ? perPerson(value, people) : null;
  const table = people ? sitePriceOf(report.prices, company?.plan ?? null, people) : null;
  const beyond = Boolean(company?.plan && people && people > (report.prices.at(-1)?.top ?? 0));

  async function save(event: FormEvent) {
    event.preventDefault();
    setChecked(true);
    if (wrong.company || wrong.value || wrong.people || wrong.day || value === null || people === null) return;
    setBusy(true); setError('');
    const data = { companyId: company?.id ?? noCompany, value, people, day, received: received && !ahead, note: note.trim() || null };
    try {
      if (sale) await changeDirectSale(sale.id, data); else await registerDirectSale(data);
      onSaved(sale ? 'Venda alterada.' : `Venda de ${money(value)} registrada para a ${company?.name ?? 'empresa'}.`);
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description="Uma venda feita fora do site. As pagas pelo site entram sozinhas." onClose={onClose} size="lg"
    title={sale ? `Alterar venda da ${target.company?.name ?? 'empresa'}` : target.company ? `Registrar venda para a ${target.company.name}` : 'Registrar venda'}>
    <form className="grid gap-4" noValidate onSubmit={event => void save(event)}>
      {error && <p className="m-0 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
      {!target.company && <Field error={checked ? wrong.company : ''} htmlFor="sale-company" label="Empresa">
        <NativeSelect data-autofocus id="sale-company" onChange={event => setCompanyId(event.target.value)} value={companyId}>
          <option value="">Escolha a empresa</option>
          {choices.map(item => <option key={item.id} value={item.id ?? ''}>{item.name}{item.isActive ? '' : ' (inativa)'}</option>)}
        </NativeSelect>
      </Field>}
      <div className="grid gap-4 sm:grid-cols-2">
        <Field error={checked ? wrong.value : ''} hint="O valor fechado, em reais." htmlFor="sale-value" label="Valor da venda">
          <Input autoComplete="off" data-autofocus={target.company ? true : undefined} id="sale-value" inputMode="decimal" onChange={event => setValueText(event.target.value)} placeholder="2.400,00" value={valueText} />
        </Field>
        <Field error={checked ? wrong.people : ''} hint="Quantas pessoas a venda cobre." htmlFor="sale-people" label="Pessoas">
          <Input id="sale-people" inputMode="numeric" max={maximumPeople} min={1} onChange={event => setPeopleText(event.target.value)} placeholder="120" step={1} type="number" value={peopleText} />
        </Field>
      </div>
      {each !== null && <p className="m-0 rounded-md bg-muted px-3 py-2 text-sm" role="status">
        <strong className="font-semibold">{money(each)} por pessoa.</strong>
        {table && value !== null && company?.plan && <>
          {' '}Pela tabela do site, o {company.plan} para até {whole(table.top)} pessoas custa {money(table.value)}.
          {value === table.value ? ' É o mesmo valor desta venda.' : ` Esta venda está ${money(Math.abs(value - table.value))} ${value > table.value ? 'acima' : 'abaixo'} da tabela.`}
        </>}
        {beyond && ' Para tantas pessoas o site não tem preço: é sob consulta.'}
      </p>}
      <div className="grid gap-4 sm:grid-cols-2">
        <Field error={checked ? wrong.day : ''} hint={ahead ? 'Data futura: é quando o pagamento deve entrar.' : 'O dia em que o pagamento entrou, ou deve entrar.'} htmlFor="sale-day" label="Data">
          <Input id="sale-day" max={lastDay} min={firstDay} onChange={event => setDay(event.target.value)} type="date" value={day} />
        </Field>
        <Switch checked={received && !ahead} className="self-start sm:mt-[1.4375rem]" description={ahead ? 'Com data futura, a venda fica como a receber.' : 'Desligado, a venda fica como a receber.'}
          disabled={ahead} id="sale-received" label="Já recebido" onChange={event => setReceived(event.target.checked)} />
      </div>
      <Field hint={`${note.length} de ${noteLength}`} htmlFor="sale-note" label="Observação (opcional)">
        <Textarea id="sale-note" maxLength={noteLength} onChange={event => setNote(event.target.value)} placeholder="Como foi fechada, forma de pagamento, nota fiscal..." rows={2} value={note} />
      </Field>
      <DialogActions>
        <Button disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
        <Button disabled={busy} type="submit">{busy ? 'Salvando...' : sale ? 'Salvar alteração' : 'Registrar venda'}</Button>
      </DialogActions>
    </form>
  </Dialog>;
}

/** The last word before a sale written by hand leaves the accounts. */
export function RemoveSaleDialog({ company, sale, onClose, onRemoved }: {
  company: FinanceCompanyRow; sale: FinanceSale; onClose: () => void; onRemoved: (message: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function remove() {
    setBusy(true); setError('');
    try {
      await removeDirectSale(sale.id);
      onRemoved('Venda excluída.');
    } catch (failure) {
      setError(getErrorMessage(failure));
      setBusy(false);
    }
  }

  return <Dialog busy={busy} description={`${money(sale.value)} da ${company.name}, de ${dayLabel(sale.day)}. Ela sai das contas e da projeção, e não dá para desfazer.`}
    onClose={onClose} size="sm" title="Excluir esta venda?">
    {error && <p className="m-0 mb-4 rounded-md bg-destructive-soft px-3 py-2 text-sm font-medium text-destructive" role="alert">{error}</p>}
    <DialogActions>
      <Button data-autofocus disabled={busy} onClick={onClose} variant="outline">Cancelar</Button>
      <Button disabled={busy} onClick={() => void remove()} variant="danger">{busy ? 'Excluindo...' : 'Excluir venda'}</Button>
    </DialogActions>
  </Dialog>;
}
