import type { RefObject } from 'react';
import { Facts } from '../Facts';
import type { Order } from '../payment';
import { DoneMark, doneTitle, EnterPortal } from './PortalDone';

/** The end of the purchase: the portal exists, at its address and with the buyer's user, and what to do next. */
export function Done({ order, heading }: { order: Order; heading: RefObject<HTMLHeadingElement | null> }) {
  return (
    <div className="flex flex-col gap-6">
      <DoneMark />
      <div className="motion-safe:animate-step-next">
        <h1 ref={heading} tabIndex={-1} className={doneTitle}>Pronto! O portal da {order.company} está no ar.</h1>
        <p className="mt-2.5 text-[17px] leading-relaxed text-muted">Entre com o seu e-mail e a senha que você criou.</p>
      </div>
      <div className="motion-safe:animate-step-next" style={{ animationDelay: '80ms' }}><Facts order={order} /></div>
      <p className="-mt-2 text-sm text-muted">Na primeira vez, o endereço pode levar até 10 minutos para abrir.</p>
      <EnterPortal address={order.key} />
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
