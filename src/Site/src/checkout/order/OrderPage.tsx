import { useRef } from 'react';
import { CheckoutHeader } from '../CheckoutHeader';
import { Missing, Opening, Refunded } from './OrderNotices';
import { OrderParts } from './OrderParts';
import { OrderReceipt } from './OrderReceipt';
import { asksForAWay, stateOf } from './orderState';
import { Part } from '../Part';
import type { Order } from '../payment';
import { PaymentsUnreachable } from '../PaymentsUnreachable';
import { useOrder } from './useOrder';
import { useOrderAnnouncement } from './useOrderAnnouncement';
import { usePayments } from '../usePayments';

/**
 * An order, from the payment to the portal. It opens by the ticket this device holds, after the checkout or from the
 * e-mail.
 */
export default function OrderPage() {
  const { payments, unreachable, retry: askPayments } = usePayments();
  const { order, missing, said, setSaid, load, show, seen } = useOrder();
  const heading = useRef<HTMLHeadingElement>(null);
  const { payment, acted } = useOrderAnnouncement(order, heading);

  const answer = (by: 'payment' | 'password') => (next: Order) => {
    if (!seen.current || stateOf(seen.current) !== stateOf(next)) acted.current = by;
    show(next);
  };

  return (
    <div className="min-h-dvh bg-canvas">
      <CheckoutHeader test={payments?.test ?? false} />
      <div className="mx-auto grid max-w-[1180px] items-start gap-6 px-5 pt-8 pb-16 sm:px-8 sm:pt-10 lg:grid-cols-[minmax(0,1fr)_360px]">
        <main className="flex min-w-0 flex-col gap-6">
          {missing ? <Part><Missing /></Part> : order && asksForAWay(order) && !payments && unreachable ? <Part><PaymentsUnreachable onRetry={askPayments} /></Part> : !order || (asksForAWay(order) && !payments) ? (
            <Part><Opening said={said} onRetry={() => { setSaid(null); void load(false); }} /></Part>
          ) : order.status === 'Refunded' ? <Part><Refunded number={order.number} /></Part> : (
            <OrderParts order={order} heading={heading} payment={payment} payments={payments} unreachable={unreachable} onRetry={askPayments} said={said} onSay={setSaid}
              onPaymentChange={answer('payment')} onPasswordCreated={answer('password')} onCheck={() => load(true)} />
          )}
        </main>
        {order && <OrderReceipt order={order} />}
      </div>
    </div>
  );
}
