import { Check } from 'lucide-react';
import { bracketText } from '../../plans';
import { dayText } from '../days';
import { money } from '../money';
import type { Order } from '../payment';

/** The order, beside whatever is being done about it: what was bought, for whom and for how much. */
export function OrderReceipt({ order }: { order: Order }) {
  const paid = order.status === 'Paid' || order.status === 'Active';
  return (
    <aside aria-labelledby="pedido-titulo" className="flex flex-col gap-5 rounded-[28px] bg-surface p-6 sm:p-7 lg:sticky lg:top-6">
      <div className="flex items-center justify-between gap-3">
        <h2 id="pedido-titulo" className="text-xl font-extrabold">Seu pedido</h2>
        {paid && <span className="inline-flex items-center gap-1.5 rounded-full bg-mint-100 px-3 py-1.5 text-[13px] font-extrabold text-leaf motion-safe:animate-pop"><Check aria-hidden="true" className="size-4" />Pago</span>}
      </div>
      <dl className="flex flex-col gap-2.5 text-[15px]">
        <Line label="Número" value={order.number} />
        <Line label="Empresa" value={order.company} />
        <Line label="Plano" value={order.plan} />
        <Line label="Pessoas" value={bracketText(order.people)} />
        <Line label="Validade" value="uma SIPAT, 30 dias de acesso" />
        {order.status === 'Pending' && order.boleto && !order.boleto.over && <Line label="Vencimento do boleto" value={dayText(order.boleto.dueOn)} />}
        <div className="mt-1 flex items-baseline justify-between gap-3 border-t border-hairline pt-3.5">
          <dt className="text-[17px] font-extrabold">Total</dt>
          <dd className="font-display text-3xl font-extrabold tracking-[-0.02em]">{money(order.value)}</dd>
        </div>
      </dl>
    </aside>
  );
}

function Line({ label, value }: { label: string; value: string }) {
  return <div className="flex justify-between gap-3"><dt className="text-muted">{label}</dt><dd className="text-right font-bold break-words">{value}</dd></div>;
}
