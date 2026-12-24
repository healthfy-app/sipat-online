import type { RefObject } from 'react';
import { dayText } from '../days';
import type { Order } from '../payment';
import { DoneMark, doneTitle, EnterPortal } from './PortalDone';

/** The end of another SIPAT: the company already has its portal and its people, so there is no password to create. */
export function Renewed({ order, heading }: { order: Order; heading: RefObject<HTMLHeadingElement | null> }) {
  return (
    <div className="flex flex-col gap-6">
      <DoneMark />
      <div className="motion-safe:animate-step-next">
        <h1 ref={heading} tabIndex={-1} className={doneTitle}>
          {order.renewedUntil ? `Sua SIPAT está aberta de novo até ${dayText(order.renewedUntil)}.` : 'Sua SIPAT está aberta de novo.'}
        </h1>
        <p className="mt-2.5 text-[17px] leading-relaxed text-muted">Entre com a sua conta de sempre.</p>
      </div>
      <EnterPortal address={order.key} />
    </div>
  );
}
