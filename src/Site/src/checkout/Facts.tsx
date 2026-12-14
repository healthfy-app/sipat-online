import { portalDomain } from '../lib/address';
import type { Order } from './payment';

const row = 'flex flex-wrap justify-between gap-x-4 gap-y-1 border-b border-line py-3.5 last:border-b-0';

/** What the buyer keeps of a company that was created: where it is, who enters and the number to quote back. */
export function Facts({ order }: { order: Order }) {
  return (
    <div className="rounded-[22px] bg-canvas px-5 py-1.5">
      <div className={row}><span className="font-semibold text-muted">Endereço</span><strong className="[overflow-wrap:anywhere] text-brand">{order.key}.{portalDomain()}</strong></div>
      <div className={row}><span className="font-semibold text-muted">Usuário</span><strong className="[overflow-wrap:anywhere]">{order.email}</strong></div>
      <div className={row}><span className="font-semibold text-muted">Pedido</span><strong className="[overflow-wrap:anywhere]">{order.number}</strong></div>
    </div>
  );
}
