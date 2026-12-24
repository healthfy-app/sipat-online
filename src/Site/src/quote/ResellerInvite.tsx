import { ArrowRight, Handshake } from 'lucide-react';

/** Whoever makes quotes to sell to other companies is a reseller: the way to ask to be a partner. */
export function ResellerInvite({ onClick }: { onClick: () => void }) {
  return (
    <button type="button" onClick={onClick}
      className="group flex cursor-pointer items-center gap-3.5 rounded-[18px] bg-forest-900 p-4 text-left text-white transition-[background-color,scale] duration-150 hover:bg-forest-800 active:scale-[0.99] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand">
      <span className="grid size-11 shrink-0 place-items-center rounded-2xl bg-signal text-forest-900"><Handshake aria-hidden="true" className="size-[22px]" /></span>
      <span className="flex min-w-0 flex-1 flex-col gap-0.5">
        <span className="text-[15px] font-extrabold">O orçamento é para um cliente seu?</span>
        <span className="text-[13px] leading-relaxed text-moss-125">Seja parceiro revendedor: tabela de revenda e portal com a sua marca, sem custo. A SIPAT Online aprova cada parceiro.</span>
      </span>
      <ArrowRight aria-hidden="true" className="size-5 shrink-0 text-signal transition-[translate] duration-200 group-hover:translate-x-0.5" />
    </button>
  );
}
