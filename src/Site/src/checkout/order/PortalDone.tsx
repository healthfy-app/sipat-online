import { ArrowRight, Check } from 'lucide-react';
import { button } from '../../components/ui';
import { portalAddress } from '../../lib/address';

/** The end of a purchase, the first one or another SIPAT: the mark that it went through and the way into the portal. */
export function DoneMark() {
  return (
    <div className="relative size-[76px]">
      <span className="absolute inset-0 rounded-full border-[3px] border-brand opacity-0 motion-safe:animate-ring" />
      <span className="absolute inset-0 grid place-items-center rounded-full bg-brand text-white motion-safe:animate-pop dark:text-forest-950"><Check aria-hidden="true" className="size-9" /></span>
    </div>
  );
}

export const doneTitle = 'font-display text-[clamp(2rem,4.4vw,2.5rem)] font-extrabold leading-[1.05] tracking-[-0.025em] text-balance outline-none';

export function EnterPortal({ address }: { address: string }) {
  return <a href={portalAddress(address)} className={button('signal', 'md', 'self-start')}>Entrar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></a>;
}
