import type { PaymentWays } from '@/api';
import { Field, Switch } from '@/components/ui/field';
import { NativeSelect } from '@/components/ui/input';
import { plural } from '@/lib/format';

/** The most days the server lets a boleto have to fall due. */
const mostDays = 30;

/** What a new account begins with: every way, and five days for a boleto. */
export const everyWay: PaymentWays = { pix: true, boleto: true, card: true, dueInDays: 5 };

export const hasAnyWay = (ways: PaymentWays) => ways.pix || ways.boleto || ways.card;

/** What the buyer may choose on the site, each way with what it means for the sale. */
export function PaymentWaysFields({ ways, onChange }: { ways: PaymentWays; onChange: (ways: PaymentWays) => void }) {
  const set = (change: Partial<PaymentWays>) => onChange({ ...ways, ...change });
  return (
    <fieldset className="m-0 grid min-w-0 gap-2 border-0 p-0">
      <legend className="mb-1.5 p-0 text-[0.8125rem] font-semibold">O que o comprador pode escolher no site</legend>
      <Switch checked={ways.pix} description="Confirma em segundos" id="payment-pix" label="Pix" onChange={event => set({ pix: event.target.checked })} />
      <Switch checked={ways.card} description="À vista, na página do Asaas" id="payment-card" label="Cartão de crédito" onChange={event => set({ card: event.target.checked })} />
      <Switch checked={ways.boleto} description="O banco leva até 3 dias úteis para confirmar" id="payment-boleto" label="Boleto" onChange={event => set({ boleto: event.target.checked })} />
      {ways.boleto && (
        <Field className="mt-1.5" hint="Se cair no fim de semana, vence na segunda-feira. O banco ainda aceita por 30 dias depois, pelo mesmo valor." htmlFor="payment-days" label="Vencimento do boleto">
          <NativeSelect id="payment-days" onChange={event => set({ dueInDays: Number(event.target.value) })} value={ways.dueInDays}>
            {Array.from({ length: mostDays }, (_, index) => index + 1).map(days => <option key={days} value={days}>{plural(days, 'dia', 'dias')} depois da compra</option>)}
          </NativeSelect>
        </Field>
      )}
      {!hasAnyWay(ways) && <p className="m-0 text-xs font-medium text-destructive" role="alert">Deixe ao menos uma ligada.</p>}
    </fieldset>
  );
}
