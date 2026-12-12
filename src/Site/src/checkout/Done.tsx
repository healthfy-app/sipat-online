import { ArrowRight, Check } from 'lucide-react';
import type { RefObject } from 'react';
import { button } from '../components/ui';
import { portalAddress, portalDomain } from '../lib/address';
import type { Order } from './payment';

/** The end of the purchase: the portal exists, at its address and with the buyer's user, and what to do next. */
export function Done({ order, heading }: { order: Order; heading: RefObject<HTMLHeadingElement | null> }) {
  const row = 'flex flex-wrap justify-between gap-x-4 gap-y-1 border-b border-line py-3.5 last:border-b-0';
  return (
    <div className="flex flex-col gap-6">
      <div className="relative size-[76px]">
        <span className="absolute inset-0 rounded-full border-[3px] border-brand opacity-0 motion-safe:animate-ring" />
        <span className="absolute inset-0 grid place-items-center rounded-full bg-brand text-white motion-safe:animate-pop dark:text-forest-950"><Check aria-hidden="true" className="size-9" /></span>
      </div>
      <div className="motion-safe:animate-step-next">
        <h1 ref={heading} tabIndex={-1} className="ph-no-capture font-display text-[clamp(2rem,4.4vw,2.5rem)] font-extrabold leading-[1.05] tracking-[-0.025em] text-balance outline-none">Pronto! O portal da {order.company} está no ar.</h1>
        <p className="mt-2.5 text-[17px] leading-relaxed text-muted">Entre com o seu e-mail e a senha que você criou.</p>
      </div>
      <div className="ph-no-capture rounded-[22px] bg-canvas px-5 py-1.5 motion-safe:animate-step-next" style={{ animationDelay: '80ms' }}>
        <div className={row}><span className="font-semibold text-muted">Endereço</span><strong className="break-all text-brand">{order.key}.{portalDomain()}</strong></div>
        <div className={row}><span className="font-semibold text-muted">Usuário</span><strong className="break-all">{order.email}</strong></div>
        <div className={row}><span className="font-semibold text-muted">Pedido</span><strong className="break-all">{order.number}</strong></div>
      </div>
      <p className="-mt-2 text-sm text-muted">Na primeira vez, o endereço pode levar até 10 minutos para abrir.</p>
      <a href={portalAddress(order.key)} className={button('signal', 'md', 'self-start')}>Entrar agora <ArrowRight aria-hidden="true" className="size-[18px]" /></a>
      <div>
        <h2 className="mb-3 text-lg font-extrabold">Próximos passos</h2>
        <ol className="flex list-decimal flex-col gap-2 pl-5 text-base leading-relaxed text-ink-soft marker:font-bold marker:text-brand">
          <li>Guarde o endereço: é o link que as pessoas da empresa vão usar.</li>
          <li>Use um treinamento pronto ou monte a sua semana.</li>
          <li>Cadastre as pessoas pela planilha do RH.</li>
          <li>Publique e acompanhe quem está em dia na Visão geral.</li>
        </ol>
      </div>
    </div>
  );
}
