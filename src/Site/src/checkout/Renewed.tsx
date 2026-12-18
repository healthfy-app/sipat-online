import { ArrowRight, Check } from 'lucide-react';
import type { RefObject } from 'react';
import { button } from '../components/ui';
import { portalAddress } from '../lib/address';
import { dayText } from './days';
import type { Order } from './payment';

/** The end of another SIPAT: the company already has its portal and its people, so there is no password to create. */
export function Renewed({ order, heading }: { order: Order; heading: RefObject<HTMLHeadingElement | null> }) {
  return (
    <div className="flex flex-col gap-6">
      <div className="relative size-[76px]">
        <span className="absolute inset-0 rounded-full border-[3px] border-brand opacity-0 motion-safe:animate-ring" />
        <span className="absolute inset-0 grid place-items-center rounded-full bg-brand text-white motion-safe:animate-pop dark:text-forest-950"><Check aria-hidden="true" className="size-9" /></span>
      </div>
      <div className="motion-safe:animate-step-next">
        <h1 ref={heading} tabIndex={-1} className="font-display text-[clamp(2rem,4.4vw,2.5rem)] font-extrabold leading-[1.05] tracking-[-0.025em] text-balance outline-none">
          {order.renewedUntil ? `Sua SIPAT está aberta de novo até ${dayText(order.renewedUntil)}.` : 'Sua SIPAT está aberta de novo.'}
        </h1>
        <p className="mt-2.5 text-[17px] leading-relaxed text-muted">Entre com a sua conta de sempre.</p>
      </div>
      <a href={portalAddress(order.key)} className={button('signal', 'md', 'self-start')}>Entrar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></a>
    </div>
  );
}
