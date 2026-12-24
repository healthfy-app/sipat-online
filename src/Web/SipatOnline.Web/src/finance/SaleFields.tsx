import { Field, Switch } from '@/components/ui/field';
import { Input } from '@/components/ui/input';
import { limits } from '@/lib/limits';
import type { useSaleForm } from './useSaleForm';

type SaleForm = ReturnType<typeof useSaleForm>;

/** How much and for how many people. `autoFocused`: the value is the first field when the company is already chosen. */
export function SaleAmountFields({ form, autoFocused }: { form: SaleForm; autoFocused: boolean }) {
  const { checked, wrong, valueText, setValueText, peopleText, setPeopleText } = form;
  return <div className="grid gap-4 sm:grid-cols-2">
    <Field error={checked ? wrong.value : ''} hint="O valor fechado, em reais." htmlFor="sale-value" label="Valor da venda">
      <Input autoComplete="off" data-autofocus={autoFocused ? true : undefined} id="sale-value" inputMode="decimal" onChange={event => setValueText(event.target.value)} placeholder="2.400,00" value={valueText} />
    </Field>
    <Field error={checked ? wrong.people : ''} hint="Quantas pessoas a venda cobre." htmlFor="sale-people" label="Pessoas">
      <Input id="sale-people" inputMode="numeric" max={limits.salePeople} min={1} onChange={event => setPeopleText(event.target.value)} placeholder="120" step={1} type="number" value={peopleText} />
    </Field>
  </div>;
}

/** When the money came, or should come. */
export function SaleDayFields({ form }: { form: SaleForm }) {
  const { checked, wrong, ahead, firstDay, lastDay, day, setDay, received, setReceived } = form;
  return <div className="grid gap-4 sm:grid-cols-2">
    <Field error={checked ? wrong.day : ''} hint={ahead ? 'Data futura: é quando o pagamento deve entrar.' : 'O dia em que o pagamento entrou, ou deve entrar.'} htmlFor="sale-day" label="Data">
      <Input id="sale-day" max={lastDay} min={firstDay} onChange={event => setDay(event.target.value)} type="date" value={day} />
    </Field>
    <Switch checked={received && !ahead} className="self-start sm:mt-[1.4375rem]" description={ahead ? 'Com data futura, a venda fica como a receber.' : 'Desligado, a venda fica como a receber.'}
      disabled={ahead} id="sale-received" label="Já recebido" onChange={event => setReceived(event.target.checked)} />
  </div>;
}
