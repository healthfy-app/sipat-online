import type { RefObject } from 'react';
import type { Said } from '../Answer';
import { CreateAccess, passwordField } from './CreateAccess';
import { Done } from './Done';
import { Door } from '../Door';
import { partsOf } from './orderState';
import { Part } from '../Part';
import type { Order, PaymentsState } from '../payment';
import { PaymentPending } from './PaymentPending';
import { PaymentsUnreachable } from '../PaymentsUnreachable';
import { Renewed } from './Renewed';
import { Title } from '../Title';

/** What a renewal the operation kept out says, before and after the payment: paying does not open it, the operation does. */
const heldRenewal = 'A nossa equipe ainda não liberou a renovação. Assim que liberar, a sua SIPAT abre de novo.';

/**
 * An order, from the payment to the portal, one part under the other: what is news comes first. With a boleto the portal
 * does not wait for the payment, so both are on the page.
 */
export function OrderParts({ order, heading, payment, payments, unreachable, onRetry, said, onSay, onPaymentChange, onPasswordCreated, onCheck }: {
  order: Order;
  heading: RefObject<HTMLHeadingElement | null>;
  /** The part of the payment, brought into view when the buyer changes it. */
  payment: RefObject<HTMLElement | null>;
  payments: PaymentsState | null;
  unreachable: boolean;
  onRetry: () => void;
  said: Said | null;
  onSay: (said: Said | null) => void;
  onPaymentChange: (next: Order) => void;
  onPasswordCreated: (next: Order) => void;
  onCheck: () => Promise<void>;
}) {
  const { shut, held, pays, opened, renewed, creates } = partsOf(order);
  /** Only the first part has the page's heading. */
  const first = (is: boolean) => (is ? heading : undefined);
  return (
    <>
      {shut && <Part><Door order={order} heading={heading} /></Part>}
      {opened && <Part><Done order={order} heading={heading} /></Part>}
      {renewed && <Part><Renewed order={order} heading={heading} /></Part>}
      {held && !pays && <Part><div><Title heading={heading}>Pagamento confirmado</Title><p role="status" className="mt-1.5 text-base leading-relaxed text-muted">{heldRenewal}</p></div></Part>}
      {pays && (
        <Part ref={payment}>
          {unreachable && <PaymentsUnreachable onRetry={onRetry} />}
          {held && <p role="status" className="text-base leading-relaxed text-muted">{heldRenewal}</p>}
          <PaymentPending order={order} payments={payments} said={said} heading={first((!order.opened || order.renewal) && !shut && !renewed)} onSay={onSay} onOrder={onPaymentChange}
            onCheck={onCheck} onAccess={creates ? toAccess : undefined} />
        </Part>
      )}
      {creates && <Part><CreateAccess order={order} onCreated={onPasswordCreated} heading={first(!pays)} /></Part>}
    </>
  );
}

/** From the boleto to the password, which is under it: the field in the middle of the screen, ready to be typed in. */
function toAccess() {
  const field = document.getElementById(passwordField);
  field?.scrollIntoView({ block: 'center', behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
  field?.focus({ preventScroll: true });
}
